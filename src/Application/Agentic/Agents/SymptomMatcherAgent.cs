using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Agentic.Events;
using EquipFlow.Application.Agentic.Services;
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

        // --- FIRST-PASS RETRIEVAL (AG-007) ---
        // The manuals are searched here, before the model is asked anything, so the groundedness
        // check below always judges passages that were actually fetched. When this was left to the
        // model, an answer that did not happen to call SearchManuals produced no evidence at all and
        // the workflow refused a symptom the corpus covers. The model may still search again.
        var evidence = new List<EvidenceChunk>();
        evidence.AddRange(await PrefetchManualsAsync(input, context, cancellationToken));

        int iteration = 0;
        string currentSystemPrompt = $"{prompt.SystemPrompt}\nYou may use the supplied SearchManuals and QueryFaultHistory tools when evidence is needed.";
        string? finalText = null;

        // --- BOUNDED ITERATION LOOP (FR-024 / AG-008) ---
        while (iteration < _maxIterations)
        {
            iteration++;
            var toolsForCall = iteration < _maxIterations ? AllowedTools : null;
            var completion = await AgentEventRecorder.CompleteAsync(
                llmProvider,
                new CompletionRequest(
                    BuildUserPrompt(prompt.UserPromptTemplate, input, evidence),
                    currentSystemPrompt,
                    Tools: toolsForCall,
                    MaxTokens: 800),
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
            }

            // A tool that returns no passages (fault history carries records, not manual text) must
            // not be treated as evidence: saying "evidence has been retrieved" after it used to spend
            // the one remaining iteration and leave the agent with nothing to ground on.
            currentSystemPrompt = evidence.Count > 0
                ? $"{prompt.SystemPrompt}\nEvidence has been retrieved. Do not call any more tools. Return the final JSON output now."
                : $"{prompt.SystemPrompt}\nNo manual passages have been retrieved yet. Call SearchManuals with the symptom text before answering.";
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
                string promptForAttempt = $"{BuildUserPrompt(prompt.UserPromptTemplate, input, evidence)}\n\nYour previous response was invalid JSON and failed to parse with the following error:\n{lastError}\nPlease correct your response and return strictly valid JSON matching the schema. Do not include Markdown or commentary.";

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

    /// <summary>
    /// Searches the manuals with the symptom text and the equipment hint before the first model
    /// call. A failure here is not fatal: the model can still ask for a search itself.
    /// </summary>
    private async Task<IReadOnlyList<EvidenceChunk>> PrefetchManualsAsync(
        SymptomMatchInput input,
        IAgentContext context,
        CancellationToken cancellationToken)
    {
        // The question as asked, searched exactly the way the rest of the app searches it, so every
        // passage the plan cites is one the user can open from the same question.
        var plain = await SearchManualsAsync(null, input, context, cancellationToken);

        // The machine the user picked, on top of it. The hint is a focus, not a fence: plant-wide
        // procedures carry no equipment tag, so it must never narrow the evidence to nothing.
        if (string.IsNullOrWhiteSpace(input.EquipmentIdHint))
        {
            return plain;
        }

        var hinted = await SearchManualsAsync(input.EquipmentIdHint, input, context, cancellationToken);
        if (hinted.Count == 0)
        {
            return plain;
        }

        // Plain results first. They are the ones the rest of the app shows for this question, so a
        // step resolved to one of them can be opened by the user from the same question; the
        // machine's own passages follow and are still in front of the model.
        var seen = plain.Select(chunk => chunk.ChunkId).ToHashSet();
        return [.. plain, .. hinted.Where(chunk => seen.Add(chunk.ChunkId))];
    }

    private async Task<IReadOnlyList<EvidenceChunk>> SearchManualsAsync(
        string? equipmentId,
        SymptomMatchInput input,
        IAgentContext context,
        CancellationToken cancellationToken)
    {
        var arguments = JsonSerializer.Serialize(
            new SearchManualsRequest(equipmentId, input.SymptomDescription, null),
            JsonOptions);

        try
        {
            var dispatchResult = await AgentEventRecorder.DispatchAsync(
                toolDispatcher,
                new ToolInvocationRequest("SearchManuals", arguments, CreateInvocationContext(context)),
                context,
                Name,
                0,
                "prefetch-search-manuals",
                cancellationToken);

            if (!dispatchResult.Succeeded)
            {
                return [];
            }

            return ReadEvidence(dispatchResult.ResultJson).ToList();
        }
        catch (OperationCanceledException)
        {
            throw;
        }
        catch (Exception)
        {
            // A search that fails is missing evidence, not a failed diagnosis: the model can still
            // ask for a search itself, and the ToolInvoked event recorded by the dispatcher keeps
            // the failure visible in the run. Turning it into a step failure would 422 the request.
            return [];
        }
    }

    private static string BuildUserPrompt(
        string template,
        SymptomMatchInput input,
        IReadOnlyList<EvidenceChunk> evidence) =>
        template
            .Replace("{SymptomDescription}", input.SymptomDescription, StringComparison.Ordinal)
            .Replace("{EquipmentId}", input.EquipmentIdHint ?? "unknown", StringComparison.Ordinal)
            .Replace("{Evidence}", EvidencePromptRenderer.Render(evidence), StringComparison.Ordinal);

    private ToolInvocationContext CreateInvocationContext(IAgentContext context) =>
        new(
            ParseGuid(context.UserId),
            context.UserRole,
            ParseGuid(context.CorrelationId),
            Guid.NewGuid(),
            Name,
            context.CorrelationId);

    /// <summary>
    /// Reads the passages out of a SearchManuals tool result.
    /// </summary>
    /// <remarks>
    /// The tool result is JSON this agent does not serialise itself, so nothing here assumes the
    /// casing of a property name or the kind of a value: the real executor writes PascalCase with
    /// GUID values, another producer writes camelCase with string ids, and a chunk that cannot be
    /// read is skipped instead of failing the whole step. Reading it strictly is how a search that
    /// returned passages ends up looking like a search that returned nothing.
    /// </remarks>
    private static List<EvidenceChunk> ReadEvidence(string? resultJson)
    {
        var chunks = new List<EvidenceChunk>();
        if (string.IsNullOrWhiteSpace(resultJson))
        {
            return chunks;
        }

        using var document = JsonDocument.Parse(resultJson);
        if (!TryGetProperty(document.RootElement, "Chunks", out var chunkArray)
            || chunkArray.ValueKind != JsonValueKind.Array)
        {
            return chunks;
        }

        foreach (var chunk in chunkArray.EnumerateArray())
        {
            if (!TryGetGuid(chunk, "ChunkId", out var chunkId)
                || !TryGetDouble(chunk, "Score", out var score))
            {
                continue;
            }

            var content = TryGetProperty(chunk, "Content", out var contentElement)
                && contentElement.ValueKind == JsonValueKind.String
                    ? contentElement.GetString() ?? string.Empty
                    : string.Empty;

            Guid documentId = Guid.Empty;
            string documentTitle = "Unknown Document";
            int? page = null;
            string? section = null;

            if (TryGetProperty(chunk, "Citation", out var citation))
            {
                TryGetGuid(citation, "DocumentId", out documentId);
                if (TryGetProperty(citation, "DocumentTitle", out var titleElement)
                    && titleElement.ValueKind == JsonValueKind.String)
                {
                    documentTitle = titleElement.GetString() ?? documentTitle;
                }

                if (TryGetProperty(citation, "Page", out var pageElement)
                    && pageElement.ValueKind == JsonValueKind.Number
                    && pageElement.TryGetInt32(out var pageNumber))
                {
                    page = pageNumber;
                }

                if (TryGetProperty(citation, "Section", out var sectionElement)
                    && sectionElement.ValueKind == JsonValueKind.String)
                {
                    section = sectionElement.GetString();
                }
            }

            chunks.Add(new EvidenceChunk(
                chunkId,
                content,
                score,
                documentId,
                documentTitle,
                page,
                section));
        }

        return chunks;
    }

    private static bool TryGetProperty(JsonElement element, string name, out JsonElement value)
    {
        if (element.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in element.EnumerateObject())
            {
                if (string.Equals(property.Name, name, StringComparison.OrdinalIgnoreCase))
                {
                    value = property.Value;
                    return true;
                }
            }
        }

        value = default;
        return false;
    }

    private static bool TryGetGuid(JsonElement element, string name, out Guid value)
    {
        value = Guid.Empty;
        if (!TryGetProperty(element, name, out var property))
        {
            return false;
        }

        return property.ValueKind switch
        {
            JsonValueKind.String => Guid.TryParse(property.GetString(), out value),
            _ => false
        };
    }

    private static bool TryGetDouble(JsonElement element, string name, out double value)
    {
        value = 0;
        if (!TryGetProperty(element, name, out var property))
        {
            return false;
        }

        return property.ValueKind switch
        {
            JsonValueKind.Number => property.TryGetDouble(out value),
            JsonValueKind.String => double.TryParse(
                property.GetString(),
                System.Globalization.NumberStyles.Float,
                System.Globalization.CultureInfo.InvariantCulture,
                out value),
            _ => false
        };
    }

    private static Guid ParseGuid(string value) =>
        Guid.TryParse(value, out var parsed) ? parsed : Guid.Empty;

    private static AgentResult<T> Failure<T>(string error) =>
        new(default!, [], false, error);
}
