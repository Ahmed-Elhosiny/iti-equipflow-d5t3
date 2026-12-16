using EquipFlow.Application.Ports.LLM;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace EquipFlow.Infrastructure.LLM;

/// <summary>
/// Resolves registered LLM generation adapters by provider key.
/// </summary>
public sealed class LLMProviderFactory : ILLMProviderFactory
{
    /// <summary>The registered key of the deterministic mock adapter.</summary>
    public const string MockProviderKey = "Mock";

    private readonly IServiceProvider _serviceProvider;
    private readonly IConfiguration _configuration;

    /// <summary>
    /// Initializes a new instance of the <see cref="LLMProviderFactory"/> class.
    /// </summary>
    /// <param name="serviceProvider">The service provider used to resolve keyed adapters.</param>
    /// <param name="configuration">The application configuration, read for the mock switch.</param>
    public LLMProviderFactory(IServiceProvider serviceProvider, IConfiguration configuration)
    {
        _serviceProvider = serviceProvider ?? throw new ArgumentNullException(nameof(serviceProvider));
        _configuration = configuration ?? throw new ArgumentNullException(nameof(configuration));
    }

    /// <summary>
    /// Gets the LLM generation adapter registered for the specified provider key.
    /// </summary>
    /// <param name="providerName">The registered provider key.</param>
    /// <returns>The matching LLM generation adapter.</returns>
    /// <exception cref="ArgumentException">Thrown when <paramref name="providerName"/> is null or whitespace.</exception>
    public ILLMGenerationPort GetProvider(string providerName)
    {
        if (string.IsNullOrWhiteSpace(providerName))
        {
            throw new ArgumentException("Provider name cannot be null or whitespace.", nameof(providerName));
        }

        if (string.Equals(providerName, MockProviderKey, StringComparison.OrdinalIgnoreCase) && !IsMockEnabled())
        {
            throw new InvalidOperationException(
                $"The {MockProviderKey} provider is disabled (Llm:{MockProviderKey}:Enabled is false), so it cannot be " +
                "used to answer a request. Configure a real provider, or enable the mock in Development only.");
        }

        return _serviceProvider.GetRequiredKeyedService<ILLMGenerationPort>(providerName);
    }

    /// <summary>
    /// The mock adapter is registered unconditionally so tests and Development can use it, but a
    /// disabled mock must never be resolvable by anything that answers a real request.
    /// </summary>
    private bool IsMockEnabled() =>
        bool.TryParse(_configuration[$"Llm:{MockProviderKey}:Enabled"], out var enabled) && enabled;
}
