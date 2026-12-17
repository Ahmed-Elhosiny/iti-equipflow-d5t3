namespace EquipFlow.Application.Ports.LLM;

/// <summary>
/// Represents a request to generate an LLM completion.
/// </summary>
/// <param name="Messages">The conversation messages supplied to the LLM.</param>
/// <param name="Tools">The tools the LLM may call, when any are available.</param>
/// <param name="Temperature">The sampling temperature for generation.</param>
/// <param name="MaxTokens">The maximum number of completion tokens, when specified.</param>
/// <param name="ReservationId">The active budget reservation id, when one is required.</param>
/// <param name="Model">
/// The model this call should run on. Null means the provider's configured model, which is what every
/// caller got before this existed; a name here wins over the configuration.
/// </param>
public sealed record LLMRequest(
    IReadOnlyList<ChatMessage> Messages,
    IReadOnlyList<ToolDefinition>? Tools,
    double Temperature,
    int? MaxTokens,
    string? ReservationId = null,
    string? Model = null);
