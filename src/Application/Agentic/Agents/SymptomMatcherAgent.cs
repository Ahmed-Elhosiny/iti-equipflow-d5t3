using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Agentic.Events;
using EquipFlow.Application.Options;
using EquipFlow.Application.Prompts;
using EquipFlow.Application.Tools.Definitions;
using EquipFlow.Application.Tools.Ports;
using Microsoft.Extensions.Options;

namespace EquipFlow.Application.Agentic.Agents;

public sealed class SymptomMatcherAgent(
    ILLMProvider llmProvider,
    IToolDispatcher toolDispatcher,
    IOptions<AgenticOptions> options) : IAgent<SymptomMatchInput, SymptomMatchOutput>
{
    private readonly int _maxIterations = options.Value.MaxIterations;
    private readonly int _maxRetries = options.Value.MaxRetries;


    private static readonly IReadOnlyList<ToolDefinition> AllowedTools =
    [
        new(
            "SearchManuals",
            "Search equipment manuals for relevant maintenance evidence.",
            ToolSchemas.SearchManualsSchema),
        new(
            "QueryFaultHistory",
            "Find historical faults for the specified equipment and symptom.",
            ToolSchemas.QueryFaultHistorySchema)
    ];

    private static readonly JsonSerializerOptions JsonOptions = new(JsonSerializerDefaults.Web);

    public string Name => "SymptomMatcher";

    public async Task<AgentResult<SymptomMatchOutput>> ExecuteAsync(
        SymptomMatchInput input,
        IAgentContext context,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(input);
        ArgumentNullException.ThrowIfNull(context);

        var prompt = AgentPromptTemplates.SymptomMatcherPrompt;
        var baseUserPrompt = prompt.UserPromptTemplate
            .Replace("{SymptomDescription}", input.SymptomDescription, StringComparison.Ordinal)
            .Replace("{EquipmentId}", input.EquipmentIdHint ?? "unknown", StringComparison.Ordinal)
            .Replace("{Evidence}", "No evidence retrieved yet.", StringComparison.Ordinal);

        var evidence = new List<EvidenceChunk>();
        var toolResults = new List<string>();
        
        int iteration = 0;
        string currentPrompt = baseUserPrompt;
        string currentSystemPrompt = $"{prompt.SystemPrompt}\nYou may use the supplied SearchManuals and QueryFaultHistory tools when evidence is needed.";
        string? finalText = null;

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
                break; // LLM provided final answer, exit tool loop
            }

            foreach (var toolCall in completion.ToolCalls)
            {
                if (!AllowedTools.Any(tool => string.Equals(tool.Name, toolCall.Name, StringComparison.OrdinalIgnoreCase)))
                {
                    return Failure<SymptomMatchOutput>($"Tool '{toolCall.Name}' is not allowed for agent '{Name}'.");
                }

                var dispatchResult = await AgentEventRecorder.DispatchAsync(
                    toolDispatcher,
                    new ToolInvocationRequest(toolCall.Name, toolCall.ArgumentsJson, CreateInvocationContext(context)),
                    context,
                    Name,
                    iteration,
                    toolCall.Id,
                    cancellationToken);

                if (!dispatchResult.Succeeded)
                {
                    return Failure<SymptomMatchOutput>(dispatchResult.ErrorMessage ?? $"Tool '{toolCall.Name}' failed.");
                }

                try
                {
                    evidence.AddRange(ReadEvidence(dispatchResult.ResultJson));
                }
                catch (JsonException exception)
                {
                    return Failure<SymptomMatchOutput>($"Tool '{toolCall.Name}' returned invalid evidence: {exception.Message}");
                }

                toolResults.Add($"Tool '{toolCall.Name}' result:\n{dispatchResult.ResultJson}");
            }

            currentPrompt = baseUserPrompt.Replace(
                "No evidence retrieved yet.",
                string.Join("\n\n", toolResults),
                StringComparison.Ordinal);
            
            currentSystemPrompt = $"{prompt.SystemPrompt}\nEvidence has been retrieved. Do not call any more tools. Return the final JSON output now.";
        }

        if (finalText is null)
        {
            // Iteration Breaker Triggered
            return Failure<SymptomMatchOutput>($"Agent '{Name}' exceeded maximum tool-calling iterations ({_maxIterations}) without producing a final output.");
        }

        // --- JSON SCHEMA RETRY LOOP ---
        string? lastError = null;
        SymptomMatchOutput? output = null;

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
                    new CompletionRequest(promptForAttempt, prompt.SystemPrompt, MaxTokens: 800),
                    context,
                    Name,
                    iteration + attempt,
                    cancellationToken);
                    
                textToParse = finalCompletion.Text;
            }

            try
            {
                output = JsonSerializer.Deserialize<SymptomMatchOutput>(textToParse, JsonOptions)
                    ?? throw new JsonException("The symptom matcher returned an empty result.");
                break;
            }
            catch (JsonException exception)
            {
                lastError = exception.Message;
                if (attempt == _maxRetries)
                {
                    return Failure<SymptomMatchOutput>(
                        $"The symptom matcher returned invalid structured output after {_maxRetries + 1} attempts: {lastError}");
                }
            }
        }
                // --- GROUNDEDNESS CHECK (AG-007) ---
        // Combine tool-retrieved evidence with any evidence the LLM might have returned directly in its JSON
        var allEvidence = evidence.Any() ? evidence : (output.EvidenceChunks ?? []).ToList();
        var maxScore = allEvidence.Any() ? allEvidence.Max(e => e.Score) : 0.0;
        var isGrounded = allEvidence.Count > 0 && maxScore > 0.4; 

        output = output! with
        {
            EquipmentId = string.IsNullOrWhiteSpace(output.EquipmentId)
                ? input.EquipmentIdHint ?? string.Empty
                : output.EquipmentId,
            ManualRevision = string.IsNullOrWhiteSpace(output.ManualRevision)
                ? "unknown"
                : output.ManualRevision,
            MatchedSymptoms = output.MatchedSymptoms is null || output.MatchedSymptoms.Count == 0
                ? [input.SymptomDescription]
                : output.MatchedSymptoms,
            IsGrounded = isGrounded
        };

                var citations = evidence
            .Select(chunk => new Citation(
                chunk.DocumentId.ToString(),
                chunk.ChunkId.ToString(),
                chunk.Section,
                chunk.Page,
                (float)chunk.Score))
            .ToArray();

        return new AgentResult<SymptomMatchOutput>(output with { EvidenceChunks = evidence }, citations);
    }

    private ToolInvocationContext CreateInvocationContext(IAgentContext context) =>
        new(
            ParseGuid(context.UserId),
            context.UserRole,
            ParseGuid(context.CorrelationId),
            Guid.NewGuid(),
            Name,
            context.CorrelationId);

    private static IEnumerable<EvidenceChunk> ReadEvidence(string? resultJson)
    {
        if (string.IsNullOrWhiteSpace(resultJson))
        {
            yield break;
        }

        using var document = JsonDocument.Parse(resultJson);
        // FIX: Tool executor serializes with default PascalCase
        if (!document.RootElement.TryGetProperty("Chunks", out var chunks))
        {
            yield break;
        }

        foreach (var chunk in chunks.EnumerateArray())
        {
            var chunkId = chunk.GetProperty("ChunkId").GetGuid();
            var content = chunk.GetProperty("Content").GetString() ?? string.Empty;
            var score = chunk.GetProperty("Score").GetDouble();
            
            Guid documentId = Guid.Empty;
            string documentTitle = "Unknown Document";
            int? page = null;
            string? section = null;

            if (chunk.TryGetProperty("Citation", out var citationElement))
            {
                if (citationElement.TryGetProperty("DocumentId", out var docIdEl) && docIdEl.ValueKind == JsonValueKind.String)
                    Guid.TryParse(docIdEl.GetString(), out documentId);
                    
                if (citationElement.TryGetProperty("DocumentTitle", out var docTitleEl) && docTitleEl.ValueKind == JsonValueKind.String)
                    documentTitle = docTitleEl.GetString() ?? "Unknown Document";
                    
                if (citationElement.TryGetProperty("Page", out var pageEl) && pageEl.ValueKind == JsonValueKind.Number)
                    page = pageEl.GetInt32();
                    
                if (citationElement.TryGetProperty("Section", out var secEl) && secEl.ValueKind == JsonValueKind.String)
                    section = secEl.GetString();
            }

            yield return new EvidenceChunk(
                chunkId,
                content,
                score,
                documentId,
                documentTitle,
                page,
                section);
        }
    }

    private static Guid ParseGuid(string value) =>
        Guid.TryParse(value, out var parsed) ? parsed : Guid.Empty;

    private static AgentResult<T> Failure<T>(string error) =>
        new(default!, [], false, error);
}