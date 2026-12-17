using System.Globalization;
using System.Text.Json;
using System.Text.Json.Nodes;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Agentic.Events;
using EquipFlow.Application.Options;
using EquipFlow.Application.Tools.Definitions;
using EquipFlow.Application.Tools.Ports;
using Microsoft.Extensions.Options;

namespace EquipFlow.Application.Agentic.Agents;

public sealed class WorkOrderGeneratorAgent(
    ILLMProvider llmProvider,
    IToolDispatcher toolDispatcher,
    IOptions<AgenticOptions> options) : IAgent<WorkOrderInput, WorkOrderOutput>
{
    private readonly int _maxIterations = options.Value.MaxIterations;
    private readonly int _maxRetries = options.Value.MaxRetries;

    private static readonly IReadOnlyList<ToolDefinition> AllowedTools =
    [
        new(
            "ValidateBudget",
            "Validate the estimated AI token cost for executing this workflow against the user's available AI API budget. Pass estimatedTokens, not physical repair costs.",
            WorkflowToolSchemas.ValidateBudgetSchema),
        new(
            "DraftWorkOrder",
            "Draft the approved work order details for the maintenance system. This does not save to the database. CALL THIS TOOL EXACTLY ONCE, then immediately return the final JSON.",
            WorkflowToolSchemas.DraftWorkOrderSchema),
    ];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    /// <summary>The argument names the DraftWorkOrder tool schema declares.</summary>
    private static readonly string[] DraftWorkOrderArguments =
    [
        "equipmentId",
        "title",
        "description",
        "estimatedCost",
        "requiredParts",
        "safetyPrerequisites"
    ];

    private const string SystemPrompt = """
        You are an Industrial Maintenance Work Order Drafter.
        Draft a precise work order from the diagnostic plan supplied by the user.
        The work order must include a clear title, actionable description, required parts, priority, and estimated physical repair cost.
        Include every mandatory safety prerequisite from the plan in the description. Do not invent diagnostic evidence or safety controls.

        STRICT WORKFLOW:
        1. Call ValidateBudget with estimatedTokens (e.g., 3000) to validate the AI API budget.
        2. Call DraftWorkOrder EXACTLY ONCE, with exactly these arguments:
           {"title": "string", "description": "string", "requiredParts": ["string"], "estimatedCost": 0}
           Do not send equipmentId or safetyPrerequisites: the system supplies them from the request.
        3. IMMEDIATELY return the final JSON work order summary. Do NOT call DraftWorkOrder more than once. Do NOT call any tools after DraftWorkOrder.

        Return strictly valid JSON only when asked for the final work order summary, in exactly this shape:
        {"title": "string", "description": "string", "requiredParts": ["string"], "priority": "string", "workOrderId": null, "summary": "string", "estimatedCost": 0}
        """;

    public string Name => "WorkOrderGenerator";

    public async Task<AgentResult<WorkOrderOutput>> ExecuteAsync(
        WorkOrderInput input,
        IAgentContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(context);

        var baseUserPrompt = $"""
            Draft a work order for equipment {input.EquipmentId}.

            Diagnostic plan:
            {JsonSerializer.Serialize(input.DiagnosticPlan, JsonOptions)}

            Use the diagnostic steps and safety prerequisites above to determine the title, description,
            required parts, priority, and estimated cost. Request ValidateBudget before DraftWorkOrder.
            """;

        int iteration = 0;
        string currentPrompt = baseUserPrompt;
        string currentSystemPrompt = SystemPrompt;
        string? finalText = null;
        
        ToolDispatchResult? approvedBudget = null;
        ToolCall? draftCall = null;
        Guid? draftedWorkOrderId = null;

        // --- BOUNDED ITERATION LOOP (FR-024 / AG-008) ---
        while (iteration < _maxIterations)
        {
            iteration++;
            var toolsForCall = iteration < _maxIterations ? AllowedTools : null;
            var completion = await AgentEventRecorder.CompleteAsync(
                llmProvider,
                new CompletionRequest(currentPrompt, currentSystemPrompt, Tools: toolsForCall, MaxTokens: 800),
                context,
                Name,
                iteration,
                cancellationToken);

            if (completion.ToolCalls is null || completion.ToolCalls.Count == 0)
            {
                finalText = completion.Text;
                break;
            }

            foreach (var toolCall in completion.ToolCalls)
            {
                if (!AllowedTools.Any(tool => string.Equals(tool.Name, toolCall.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    return Failure<WorkOrderOutput>($"Tool '{toolCall.Name}' is not allowed for agent '{Name}'.");
                }

                // The schema requires equipmentId and safetyPrerequisites, and the model has neither:
                // the equipment is the one the workflow is running for, and the safety list is the
                // plan's. Filling them here is the same rule as the step citations: never ask a model
                // for a value it cannot know.
                var dispatchCall = string.Equals(toolCall.Name, "DraftWorkOrder", StringComparison.OrdinalIgnoreCase)
                    ? toolCall with { ArgumentsJson = CompleteDraftWorkOrderArguments(toolCall.ArgumentsJson, input) }
                    : toolCall;

                var dispatchResult = await DispatchAsync(dispatchCall, context, cancellationToken);
                if (!dispatchResult.Succeeded)
                {
                    return Failure<WorkOrderOutput>(dispatchResult.ErrorMessage ?? $"Tool '{toolCall.Name}' failed.");
                }

                if (string.Equals(toolCall.Name, "ValidateBudget", StringComparison.OrdinalIgnoreCase))
                {
                    if (!IsBudgetApproved(dispatchResult.ResultJson, out var budgetError))
                    {
                        return Failure<WorkOrderOutput>(budgetError);
                    }
                    approvedBudget = dispatchResult;
                }
                else if (string.Equals(toolCall.Name, "DraftWorkOrder", StringComparison.OrdinalIgnoreCase))
                {
                    draftCall = dispatchCall;
                    draftedWorkOrderId = ReadWorkOrderId(dispatchResult.ResultJson);
                }

                currentPrompt += $"\n\nTool '{toolCall.Name}' result:\n{dispatchResult.ResultJson}";
            }
            
            currentSystemPrompt = SystemPrompt + "\nYou have executed the tools. STOP calling tools. IMMEDIATELY return the final JSON work order summary now.";
        }

        if (finalText is null)
        {
            // Iteration Breaker Triggered
            return Failure<WorkOrderOutput>($"Agent '{Name}' exceeded maximum tool-calling iterations ({_maxIterations}) without producing a final output.");
        }
        
        if (approvedBudget is null)
        {
            return Failure<WorkOrderOutput>("The work order generator must validate the budget before creation.");
        }

        // --- JSON SCHEMA RETRY LOOP ---
        string? lastError = null;
        WorkOrderOutput? output = null;

        for (int attempt = 0; attempt <= _maxRetries; attempt++)
        {
            string textToParse;
            
            if (attempt == 0)
            {
                textToParse = finalText;
            }
            else
            {
                string promptForAttempt = $"{currentPrompt}\n\nYour previous response was invalid JSON and failed to parse with the following error:\n{lastError}\nPlease correct your response and return strictly valid JSON matching the schema. Do not include Markdown or commentary.";

                var finalCompletion = await AgentEventRecorder.CompleteAsync(
                    llmProvider,
                    new CompletionRequest(promptForAttempt, SystemPrompt, MaxTokens: 800),
                    context,
                    Name,
                    iteration + attempt,
                    cancellationToken);
                    
                textToParse = finalCompletion.Text;
            }

            try
            {
                output = JsonSerializer.Deserialize<WorkOrderOutput>(textToParse, JsonOptions)
                    ?? throw new JsonException("The work order generator returned an empty result.");
                break; 
            }
            catch (JsonException exception)
            {
                lastError = exception.Message;
                if (attempt == _maxRetries)
                {
                    return Failure<WorkOrderOutput>(
                        $"The work order generator returned invalid structured output after {_maxRetries + 1} attempts: {lastError}");
                }
            }
        }

        return new AgentResult<WorkOrderOutput>(
            output! with
            {
                WorkOrderId = draftedWorkOrderId, 
                Summary = string.IsNullOrWhiteSpace(output!.Summary)
                    ? (output.Description ?? string.Empty)
                    : output.Summary,
                EstimatedCost = output.EstimatedCost == 0 && draftCall is not null
                    ? ReadEstimatedCost(draftCall.ArgumentsJson)
                    : output.EstimatedCost,
                RequiredParts = output.RequiredParts ?? [],
                Title = output.Title ?? "Draft Work Order",
                Description = output.Description ?? string.Empty,
                Priority = output.Priority ?? "Medium"
            },
            []);
    }

    /// <summary>
    /// Completes the DraftWorkOrder arguments the model cannot know, and matches their names to the
    /// tool schema.
    /// </summary>
    /// <remarks>
    /// The prompt documents the work order as Title, Description, RequiredParts, Priority and
    /// EstimatedCost, while the tool schema asks for equipmentId, title, description, estimatedCost,
    /// requiredParts and safetyPrerequisites. A model that follows the prompt therefore sends names
    /// the schema does not recognise and omits two properties it was never told about, and the call
    /// is blocked before the executor sees it. The equipment id and the safety prerequisites are
    /// held by this agent, so they are filled here; the property names are matched
    /// case-insensitively because the two contracts disagree about their casing.
    /// </remarks>
    private static string CompleteDraftWorkOrderArguments(string argumentsJson, WorkOrderInput input)
    {
        if (string.IsNullOrWhiteSpace(argumentsJson))
        {
            return argumentsJson;
        }

        JsonNode? parsed;
        try
        {
            parsed = JsonNode.Parse(argumentsJson);
        }
        catch (JsonException)
        {
            return argumentsJson;
        }

        if (parsed is not JsonObject received)
        {
            return argumentsJson;
        }

        var arguments = new JsonObject();
        foreach (var property in received)
        {
            var canonicalName = DraftWorkOrderArguments.FirstOrDefault(
                name => string.Equals(name, property.Key, StringComparison.OrdinalIgnoreCase));
            if (canonicalName is not null)
            {
                arguments[canonicalName] = property.Value?.DeepClone();
            }
        }

        if (!string.IsNullOrWhiteSpace(input.EquipmentId)
            && !string.Equals(input.EquipmentId, "unknown", StringComparison.OrdinalIgnoreCase))
        {
            arguments["equipmentId"] = input.EquipmentId;
        }

        var prerequisites = (input.DiagnosticPlan?.SafetyPrerequisites ?? [])
            .Select(prerequisite => prerequisite.Description)
            .Where(description => !string.IsNullOrWhiteSpace(description))
            .ToList();

        if (prerequisites.Count > 0 && !HasItems(arguments["safetyPrerequisites"]))
        {
            var array = new JsonArray();
            foreach (var prerequisite in prerequisites)
            {
                array.Add(prerequisite);
            }

            arguments["safetyPrerequisites"] = array;
        }

        // A model that writes the cost as a string is describing a number, and the schema asks for a
        // number. Anything else is left for the validator to report.
        if (arguments["estimatedCost"] is JsonValue cost
            && cost.TryGetValue<string>(out var costText)
            && decimal.TryParse(costText, NumberStyles.Number, CultureInfo.InvariantCulture, out var costValue))
        {
            arguments["estimatedCost"] = costValue;
        }

        return arguments.ToJsonString();
    }

    private static bool HasItems(JsonNode? node) => node is JsonArray array && array.Count > 0;

    private async Task<ToolDispatchResult> DispatchAsync(
        ToolCall toolCall,
        IAgentContext context,
        CancellationToken cancellationToken) =>
        await AgentEventRecorder.DispatchAsync(
            toolDispatcher,
            new ToolInvocationRequest(
                toolCall.Name,
                toolCall.ArgumentsJson,
                CreateInvocationContext(context)),
            context,
            Name,
            1,
            toolCall.Id,
            cancellationToken);

    private ToolInvocationContext CreateInvocationContext(IAgentContext context) =>
        new(
            ParseGuid(context.UserId),
            context.UserRole,
            ParseGuid(context.CorrelationId),
            Guid.NewGuid(),
            Name,
            context.CorrelationId);

    private static bool IsBudgetApproved(string? resultJson, out string error)
    {
        error = "Budget validation was rejected.";
        try
        {
            using var document = JsonDocument.Parse(resultJson ?? throw new JsonException("Budget result was empty."));
            if (!document.RootElement.TryGetProperty("IsApproved", out var isApproved) || !isApproved.GetBoolean())
            {
                error = document.RootElement.TryGetProperty("Reason", out var reason)
                    ? reason.GetString() ?? error
                    : error;
                return false;
            }

            return true;
        }
        catch (JsonException exception)
        {
            error = $"Budget validation returned invalid structured output: {exception.Message}";
            return false;
        }
    }

    private static decimal ReadEstimatedCost(string argumentsJson)
    {
        using var document = JsonDocument.Parse(argumentsJson);
        return document.RootElement.TryGetProperty("estimatedCost", out var cost)
            ? cost.GetDecimal()
            : 0;
    }
        private static Guid? ReadWorkOrderId(string? resultJson)
    {
        if (string.IsNullOrWhiteSpace(resultJson)) return null;
        try
        {
            using var document = JsonDocument.Parse(resultJson);
            return document.RootElement.TryGetProperty("workOrderId", out var idProp) && idProp.ValueKind == JsonValueKind.String
                ? Guid.TryParse(idProp.GetString(), out var id) ? id : null
                : null;
        }
        catch
        {
            return null;
        }
    }
    private static Guid ParseGuid(string value) =>
        Guid.TryParse(value, out var parsed) ? parsed : Guid.Empty;

    private static AgentResult<T> Failure<T>(string error) =>
        new(default!, [], false, error);
}
