using EquipFlow.Application.Ports.LLM;
using EquipFlow.Infrastructure.Extensions;
using EquipFlow.Infrastructure.LLM;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace EquipFlow.Infrastructure.Tests.LLM;

public sealed class LLMProviderFactoryTests
{
    [Fact]
    public void GetProvider_WhenMockIsDisabled_RefusesToHandItBack()
    {
        var factory = BuildFactory(mockEnabled: false);

        var exception = Assert.Throws<InvalidOperationException>(
            () => factory.GetProvider(LLMProviderFactory.MockProviderKey));

        Assert.Contains("disabled", exception.Message, StringComparison.OrdinalIgnoreCase);
    }

    [Fact]
    public void GetProvider_WhenMockIsEnabled_ReturnsTheMockAdapter()
    {
        var factory = BuildFactory(mockEnabled: true);

        var provider = factory.GetProvider(LLMProviderFactory.MockProviderKey);

        Assert.IsType<MockLLMGenerationAdapter>(provider);
    }

    [Fact]
    public void GetProvider_WhenTheSwitchIsAbsent_TreatsTheMockAsDisabled()
    {
        var factory = BuildFactory(mockEnabled: null);

        Assert.Throws<InvalidOperationException>(
            () => factory.GetProvider(LLMProviderFactory.MockProviderKey));
    }

    [Fact]
    public void GetProvider_WhenMockIsDisabled_StillResolvesARealProvider()
    {
        var factory = BuildFactory(mockEnabled: false);

        var provider = factory.GetProvider("Ollama");

        Assert.IsType<OllamaLLMGenerationAdapter>(provider);
    }

    private static LLMProviderFactory BuildFactory(bool? mockEnabled)
    {
        var settings = new Dictionary<string, string?>
        {
            ["Llm:Ollama:BaseUrl"] = "http://localhost:11434",
            ["Llm:Ollama:Model"] = "qwen2.5:7b-instruct",
            ["Llm:Ollama:EmbeddingModel"] = "mxbai-embed-large",
            ["Llm:OpenAI:ApiKey"] = "test-key",
            ["Llm:OpenAI:Endpoint"] = "https://api.openai.com/v1",
            ["Llm:OpenAI:Model"] = "gpt-4o-mini"
        };

        if (mockEnabled.HasValue)
        {
            settings["Llm:Mock:Enabled"] = mockEnabled.Value ? "true" : "false";
        }

        var configuration = new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
        var services = new ServiceCollection();
        services.AddLogging();
        services.AddLLMProviders(configuration);

        return new LLMProviderFactory(services.BuildServiceProvider(), configuration);
    }
}
