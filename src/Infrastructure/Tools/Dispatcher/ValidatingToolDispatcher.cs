using System.Text.Json;
using System.Text.Json.Nodes;
using EquipFlow.Application.Tools.Definitions;
using EquipFlow.Application.Tools.Ports;
using Json.Schema;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Infrastructure.Tools.Dispatcher;

/// <summary>
/// Decorates tool dispatch with schema validation for TL-006, mitigating Insecure Output Handling.
/// </summary>
public sealed class ValidatingToolDispatcher : IToolDispatcher
{
    private static readonly Dictionary<string, string> ToolSchemasMap;
    private readonly IToolDispatcher _innerDispatcher;
    private readonly ILogger<ValidatingToolDispatcher> _logger;

    /// <summary>How many schema failures a single log line reports.</summary>
    private const int MaxReportedFailures = 5;

    /// <summary>How much of the received arguments a log line echoes back.</summary>
    private const int MaxEchoedArgumentLength = 400;

    static ValidatingToolDispatcher()
    {
        ToolSchemasMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase)
        {
            ["SearchManuals"] = ToolSchemas.SearchManualsSchema,
            ["QueryFaultHistory"] = ToolSchemas.QueryFaultHistorySchema,
            ["GetEquipmentSpecs"] = ToolSchemas.GetEquipmentSpecsSchema,
            ["GenerateSafetyChecklist"] = ToolSchemas.GenerateSafetyChecklistSchema,
            ["DraftWorkOrder"] = WorkflowToolSchemas.DraftWorkOrderSchema,
            ["CreateWorkOrder"] = WorkflowToolSchemas.CreateWorkOrderSchema,
            ["ValidateBudget"] = WorkflowToolSchemas.ValidateBudgetSchema,
            ["CheckApprovalStatus"] = WorkflowToolSchemas.CheckApprovalStatusSchema,
            ["EmitAgentEvent"] = WorkflowToolSchemas.EmitAgentEventSchema
        };
    }

    /// <summary>
    /// Initializes a new instance of the <see cref="ValidatingToolDispatcher"/> class.
    /// </summary>
    /// <param name="innerDispatcher">The dispatcher to invoke after validation succeeds.</param>
    /// <param name="logger">The logger used to record validation failures.</param>
    public ValidatingToolDispatcher(
        IToolDispatcher innerDispatcher,
        ILogger<ValidatingToolDispatcher> logger)
    {
        ArgumentNullException.ThrowIfNull(innerDispatcher);
        ArgumentNullException.ThrowIfNull(logger);

        _innerDispatcher = innerDispatcher;
        _logger = logger;
    }

    /// <inheritdoc />
    public async Task<ToolDispatchResult> DispatchAsync(
        ToolInvocationRequest request,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(request);

        if (ToolSchemasMap.TryGetValue(request.ToolName, out var schemaText))
        {
            try
            {
                var schema = JsonSchema.FromText(schemaText);
                var jsonNode = JsonNode.Parse(request.ArgumentsJson);
                var jsonElement = jsonNode?.Deserialize<JsonElement>()
                    ?? throw new JsonException("Tool arguments cannot be null.");
                var evaluation = schema.Evaluate(
                    jsonElement,
                    new EvaluationOptions { OutputFormat = OutputFormat.List });

                if (!evaluation.IsValid)
                {
                    const string errorCode = "INVALID_TOOL_ARGUMENTS";

                    // The failing path and the arguments that failed it are the two things that make
                    // this diagnosable. A bare "failed schema validation" costs a run and a guess.
                    var failures = DescribeFailures(evaluation);
                    var received = Truncate(request.ArgumentsJson);
                    var errorMessage =
                        $"Arguments for tool '{request.ToolName}' failed JSON schema validation: {failures}. Received: {received}";

                    _logger.LogWarning(
                        "Tool invocation blocked by validation. ToolName: {ToolName}, ErrorCode: {ErrorCode}, Failures: {Failures}, ReceivedArguments: {ReceivedArguments}",
                        request.ToolName,
                        errorCode,
                        failures,
                        received);

                    return new ToolDispatchResult(
                        request.ToolName,
                        false,
                        ToolDispatchStatus.BlockedByValidation,
                        null,
                        errorCode,
                        errorMessage);
                }
            }
            catch (JsonException exception)
            {
                const string errorCode = "INVALID_TOOL_ARGUMENTS";
                var errorMessage = $"Arguments for tool '{request.ToolName}' are not valid JSON.";

                _logger.LogWarning(
                    exception,
                    "Tool invocation blocked because its arguments are not valid JSON. ToolName: {ToolName}, ErrorCode: {ErrorCode}",
                    request.ToolName,
                    errorCode);

                return new ToolDispatchResult(
                    request.ToolName,
                    false,
                    ToolDispatchStatus.BlockedByValidation,
                    null,
                    errorCode,
                    errorMessage);
            }
        }

        return await _innerDispatcher.DispatchAsync(request, cancellationToken);
    }
    /// <summary>
    /// Flattens the validator's report into "path: reason" lines, so the log names the property that
    /// failed instead of only that something did.
    /// </summary>
    private static string DescribeFailures(EvaluationResults evaluation)
    {
        var failures = new List<string>();
        CollectFailures(evaluation, failures);

        if (failures.Count == 0)
        {
            return "the validator reported no detail";
        }

        var shown = failures.Take(MaxReportedFailures).ToList();
        var text = string.Join("; ", shown);
        return failures.Count > shown.Count
            ? $"{text}; and {failures.Count - shown.Count} more"
            : text;
    }

    private static void CollectFailures(EvaluationResults evaluation, List<string> failures)
    {
        if (evaluation.Errors is { Count: > 0 })
        {
            var location = evaluation.InstanceLocation.ToString();
            var path = string.IsNullOrEmpty(location) ? "#" : location;
            foreach (var error in evaluation.Errors)
            {
                // The key is the keyword that failed ("required", "type", "enum"), which is the part
                // that says what kind of mistake it was; the value is the human-readable reason.
                failures.Add(string.IsNullOrEmpty(error.Key) || error.Key == "/"
                    ? $"{path}: {error.Value}"
                    : $"{path} ({error.Key.TrimStart('/')}): {error.Value}");
            }
        }

        if (evaluation.Details is not { Count: > 0 })
        {
            return;
        }

        foreach (var detail in evaluation.Details)
        {
            CollectFailures(detail, failures);
        }
    }

    private static string Truncate(string? arguments)
    {
        if (string.IsNullOrWhiteSpace(arguments))
        {
            return "(empty)";
        }

        return arguments.Length <= MaxEchoedArgumentLength
            ? arguments
            : arguments[..MaxEchoedArgumentLength] + "...";
    }

}
