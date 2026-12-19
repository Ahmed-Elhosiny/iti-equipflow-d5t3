namespace EquipFlow.Application.Options;

/// <summary>
/// Settings that apply to the whole LLM provider chain, bound from the <c>Llm</c> section.
/// </summary>
public sealed class LlmOptions
{
    /// <summary>
    /// Gets or sets how long one provider attempt may take before it is abandoned.
    /// </summary>
    /// <remarks>
    /// This is per attempt, not per request: a chain that retries gets this long on each try, and a
    /// timed-out attempt is treated like any other transient provider failure, so it is retried and
    /// then handed to the next provider. The value used to be a 300-second constant inside the
    /// OpenAI client, which meant a hung provider held the request for four times five minutes
    /// before a fallback was even considered.
    /// </remarks>
    public int RequestTimeoutSeconds { get; set; } = 60;
}
