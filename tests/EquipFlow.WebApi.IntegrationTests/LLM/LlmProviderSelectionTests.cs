using EquipFlow.WebApi.Configuration;
using FluentAssertions;
using Microsoft.Extensions.Configuration;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.LLM;

/// <summary>
/// The startup rule that a configured provider which cannot run stops the app, instead of being
/// silently replaced by another one.
/// </summary>
public sealed class LlmProviderSelectionTests
{
    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("PUT_YOUR_KEY_HERE")]
    [InlineData("REPLACE_ME")]
    public void Resolve_RefusesToStartWhenOpenAiIsPrimaryWithoutAUsableKey(string? apiKey)
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "OpenAI",
            ["Llm:OpenAI:ApiKey"] = apiKey
        });

        var act = () => LlmProviderSelection.Resolve(configuration);

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Llm:OpenAI:ApiKey")
            .And.Contain("Llm:Mock:Enabled");
    }

    [Fact]
    public void Resolve_KeepsOpenAiAsPrimaryWhenAKeyIsConfigured()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "OpenAI",
            ["Llm:OpenAI:ApiKey"] = "sk-test-not-a-placeholder"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Primary.Should().Be("OpenAI");
        selection.HasUsableOpenAiKey.Should().BeTrue();
        selection.Chain.Should().Equal("OpenAI");
    }

    [Fact]
    public void Resolve_DoesNotSwitchAwayFromOpenAiWhenTheKeyIsMissing()
    {
        // The old behaviour replaced the primary with Ollama here. That substitution is what made a
        // dead endpoint look healthy, so the only acceptable outcomes are the configured provider or
        // a refusal to start.
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "OpenAI",
            ["Llm:Ollama:BaseUrl"] = "http://localhost:11434"
        });

        var act = () => LlmProviderSelection.Resolve(configuration);

        act.Should().Throw<InvalidOperationException>();
    }

    [Fact]
    public void Resolve_RunsTheMockWhenItIsBothSelectedAndEnabled()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Mock",
            ["Llm:Mock:Enabled"] = "true"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Primary.Should().Be("Mock");
        selection.Chain.Should().Equal("Mock");
    }

    [Fact]
    public void Resolve_RefusesTheMockWhenItIsNotEnabled()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Mock",
            ["Llm:Mock:Enabled"] = "false"
        });

        var act = () => LlmProviderSelection.Resolve(configuration);

        act.Should().Throw<InvalidOperationException>()
            .Which.Message.Should().Contain("Llm:Mock:Enabled");
    }

    [Fact]
    public void Resolve_LeavesOllamaAsPrimaryWithoutAKey()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Ollama",
            ["Llm:OpenAI:ApiKey"] = ""
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Primary.Should().Be("Ollama");
        selection.HasUsableOpenAiKey.Should().BeFalse();
    }

    [Fact]
    public void Resolve_ForTheComposeApiService_RunsOllamaAloneAndNamesNoMock()
    {
        // The api service's LLM block in docker-compose.yml: one provider, no fallback, no hosted
        // key. It used to name Mock here, which this stack disables, so the provider factory threw
        // before the chain's retry loop and a hiccup in Ollama surfaced as a 503.
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Ollama",
            ["Llm:FallbackProvider"] = string.Empty,
            ["Llm:Ollama:BaseUrl"] = "http://ollama:11434",
            ["Llm:Ollama:Model"] = "qwen2.5:7b-instruct",
            ["Llm:OpenAI:ApiKey"] = string.Empty
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Primary.Should().Be("Ollama");
        selection.Fallback.Should().BeEmpty();
        selection.Chain.Should().Equal("Ollama");
    }

    [Fact]
    public void Resolve_WhenTheFallbackRepeatsThePrimary_DropsIt()
    {
        // What compose would resolve to if the fallback were pointed at Ollama the way the
        // Development settings are: Ollama alone, never Ollama then Ollama.
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Ollama",
            ["Llm:FallbackProvider"] = "Ollama"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Chain.Should().Equal("Ollama");
    }

    [Fact]
    public void Resolve_DefaultsToOllamaWhenNoProviderIsConfigured()
    {
        var selection = LlmProviderSelection.Resolve(Build([]));

        selection.Primary.Should().Be("Ollama");
        selection.Chain.Should().Equal("Ollama");
    }

    [Fact]
    public void Resolve_KeepsADistinctFallback()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Ollama",
            ["Llm:FallbackProvider"] = "Mock",
            ["Llm:Mock:Enabled"] = "true"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Chain.Should().Equal("Ollama", "Mock");
    }

    [Fact]
    public void Resolve_DropsAFallbackThatRepeatsThePrimary()
    {
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Ollama",
            ["Llm:FallbackProvider"] = "ollama"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Chain.Should().Equal("Ollama");
    }

    [Fact]
    public void Resolve_PassesThroughProviderNamesItDoesNotKnow()
    {
        // Anything else is the factory's business, not this rule's: it keeps the existing behaviour
        // for a provider registered elsewhere, as the fallback tests rely on.
        var configuration = Build(new()
        {
            ["Llm:DefaultProvider"] = "Flaky",
            ["Llm:FallbackProvider"] = "Healthy"
        });

        var selection = LlmProviderSelection.Resolve(configuration);

        selection.Chain.Should().Equal("Flaky", "Healthy");
    }

    private static IConfiguration Build(Dictionary<string, string?> settings) =>
        new ConfigurationBuilder().AddInMemoryCollection(settings).Build();
}
