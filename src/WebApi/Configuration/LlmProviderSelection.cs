namespace EquipFlow.WebApi.Configuration;

/// <summary>
/// The LLM provider chain the API runs with, resolved from configuration.
/// </summary>
/// <remarks>
/// A provider that is named in configuration but cannot run is a configuration error, and startup
/// stops on it. Replacing it quietly is what let the API answer from a dead endpoint while the
/// startup line still reported a healthy chain: a placeholder OpenAI key was silently swapped for
/// Ollama, and nothing said so.
/// </remarks>
/// <param name="Primary">The provider that answers when it can.</param>
/// <param name="Fallback">The provider tried after the primary, or an empty string for none.</param>
/// <param name="HasUsableOpenAiKey">Whether a real OpenAI key is configured.</param>
public sealed record LlmProviderSelection(string Primary, string Fallback, bool HasUsableOpenAiKey)
{
    /// <summary>The registered key of the hosted OpenAI provider.</summary>
    public const string OpenAiProviderKey = "OpenAI";

    /// <summary>The registered key of the local Ollama provider.</summary>
    public const string OllamaProviderKey = "Ollama";

    /// <summary>The registered key of the deterministic mock provider.</summary>
    public const string MockProviderKey = "Mock";

    private const string OpenAiApiKeySetting = "Llm:OpenAI:ApiKey";
    private const string MockEnabledSetting = "Llm:Mock:Enabled";
    private const string DefaultProviderSetting = "Llm:DefaultProvider";

    /// <summary>Gets the ordered providers a request is tried against.</summary>
    public IReadOnlyList<string> Chain =>
        string.IsNullOrWhiteSpace(Fallback) ? [Primary] : [Primary, Fallback];

    /// <summary>
    /// Resolves the chain from configuration.
    /// </summary>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The resolved selection.</returns>
    /// <exception cref="InvalidOperationException">
    /// Thrown when the configured primary provider cannot run with the rest of the configuration.
    /// The message names the setting to fix and the two documented ways to fix it.
    /// </exception>
    public static LlmProviderSelection Resolve(IConfiguration configuration)
    {
        ArgumentNullException.ThrowIfNull(configuration);

        var configuredPrimary = configuration[DefaultProviderSetting];
        var primary = string.IsNullOrWhiteSpace(configuredPrimary) ? OllamaProviderKey : configuredPrimary;
        var fallback = configuration["Llm:FallbackProvider"] ?? string.Empty;

        var hasUsableOpenAiKey = HasUsableApiKey(configuration[OpenAiApiKeySetting]);
        var mockEnabled = bool.TryParse(configuration[MockEnabledSetting], out var enabled) && enabled;

        if (IsOpenAi(primary) && !hasUsableOpenAiKey)
        {
            throw new InvalidOperationException(
                $"FATAL CONFIGURATION ERROR: {DefaultProviderSetting} is '{primary}', but {OpenAiApiKeySetting} is " +
                "missing or still a placeholder, so the primary provider cannot run. Either set a real key with " +
                $"`dotnet user-secrets set \"{OpenAiApiKeySetting}\" \"<your key>\" --project src/WebApi`, or run " +
                $"without a key by setting {DefaultProviderSetting} to '{MockProviderKey}' and {MockEnabledSetting} " +
                "to true. The README section 'Choosing an LLM provider' describes both paths.");
        }

        if (IsMock(primary) && !mockEnabled)
        {
            throw new InvalidOperationException(
                $"FATAL CONFIGURATION ERROR: {DefaultProviderSetting} is '{MockProviderKey}', but {MockEnabledSetting} " +
                $"is false, so no provider can answer. Set {MockEnabledSetting} to true for a run without a key, or " +
                "configure a real provider. The README section 'Choosing an LLM provider' describes both paths.");
        }

        // A fallback that repeats the primary adds nothing.
        if (!string.IsNullOrWhiteSpace(fallback) && string.Equals(fallback, primary, StringComparison.OrdinalIgnoreCase))
        {
            fallback = string.Empty;
        }

        return new LlmProviderSelection(primary, fallback, hasUsableOpenAiKey);
    }

    private static bool IsOpenAi(string providerName) =>
        string.Equals(providerName, OpenAiProviderKey, StringComparison.OrdinalIgnoreCase);

    private static bool IsMock(string providerName) =>
        string.Equals(providerName, MockProviderKey, StringComparison.OrdinalIgnoreCase);

    /// <summary>
    /// A key counts as usable when it is present and is not one of the placeholders the sample
    /// configuration ships with. The OpenAI adapter throws in its constructor without a key, so an
    /// unusable key must never reach it.
    /// </summary>
    private static bool HasUsableApiKey(string? apiKey) =>
        !string.IsNullOrWhiteSpace(apiKey)
        && !apiKey.Contains("REPLACE_ME", StringComparison.OrdinalIgnoreCase)
        && !apiKey.Contains("YOUR_", StringComparison.OrdinalIgnoreCase);
}
