using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EquipFlow.Infrastructure.Extensions;

/// <summary>
/// Provides dependency injection registrations for LLM providers.
/// </summary>
public static class LLMServiceCollectionExtensions
{
    /// <summary>
    /// Registers the configured LLM providers and their supporting services.
    /// </summary>
    /// <remarks>
    /// Every provider option binds from a single root section, <c>Llm</c>, so the same keys work
    /// from appsettings.json, from environment variables (Llm__Ollama__BaseUrl) and from
    /// docker-compose. Do not add a second binding root: a provider that binds top-level while the
    /// configuration nests under Llm silently falls back to its defaults (localhost URLs).
    /// </remarks>
    /// <param name="services">The service collection to configure.</param>
    /// <param name="configuration">The application configuration.</param>
    /// <returns>The configured service collection.</returns>
    public static IServiceCollection AddLLMProviders(
        this IServiceCollection services,
        IConfiguration configuration)
    {
        services.AddHttpClient();
        services.Configure<Application.Options.LlmOptions>(
            configuration.GetSection("Llm"));
        services.Configure<Application.Options.OpenAIOptions>(
            configuration.GetSection("Llm:OpenAI"));
        services.Configure<Application.Options.OllamaOptions>(
            configuration.GetSection("Llm:Ollama"));
        services.AddKeyedSingleton<Application.Ports.LLM.ILLMGenerationPort, Infrastructure.LLM.MockLLMGenerationAdapter>("Mock");
        services.AddKeyedSingleton<Application.Ports.LLM.ILLMGenerationPort, Infrastructure.LLM.OpenAILLMGenerationAdapter>("OpenAI");
        services.AddKeyedSingleton<Application.Ports.LLM.ILLMGenerationPort, Infrastructure.LLM.OllamaLLMGenerationAdapter>("Ollama");
        services.AddSingleton<Application.Ports.LLM.ILLMProviderFactory, LLM.LLMProviderFactory>();

        // The summary above a quoted answer is one more model call, so it is wired with the model
        // providers it uses rather than with the endpoints that ask for it.
        services.AddScoped<Application.Search.Services.AnswerSummaryWriter>();

        return services;
    }
}
