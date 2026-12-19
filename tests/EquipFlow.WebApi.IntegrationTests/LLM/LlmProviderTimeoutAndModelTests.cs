using System.Diagnostics;
using System.Net;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Ports.LLM;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.LLM;

/// <summary>
/// The two things a fallback provider needs in order to be worth having: a primary that gives up in
/// time, and a model name the fallback can actually serve.
/// </summary>
/// <remarks>
/// Driven through the real registration, because the deadline lives in the chain and the model is
/// resolved there. Both tests use a one-second deadline so they run in seconds rather than minutes.
/// </remarks>
public sealed class LlmProviderTimeoutAndModelTests
{
    private const string OpenAi = "OpenAI";
    private const string Ollama = "Ollama";
    private const string OllamaModel = "qwen2.5:7b-instruct";

    [Fact]
    public async Task CompleteAsync_WhenThePrimaryHangs_FallsBackAndReportsTheProviderThatAnswered()
    {
        using var factory = new ChainFactory(primaryHangs: true);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var stopwatch = Stopwatch.StartNew();
        var result = await provider.CompleteAsync(new CompletionRequest(
            "How do I replace the mechanical seal on P-101?",
            Model: "auto",
            ReservationId: "res-1"));
        stopwatch.Stop();

        // The answer is the fallback's, and it says so.
        result.ProviderName.Should().Be(Ollama);
        result.ModelIdentifier.Should().Be(OllamaModel);
        factory.Stub.CallsTo(OpenAi).Should().Be(1);
        factory.Stub.CallsTo(Ollama).Should().Be(1);

        // The whole point of the deadline: the hang is bounded by the configured second, not by a
        // five-minute constant.
        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(15));
    }

    [Fact]
    public async Task CompleteAsync_ATimedOutAttemptIsRetriedBeforeTheChainMovesOn()
    {
        using var factory = new ChainFactory(primaryHangs: true, maxLlmRetries: 1);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var result = await provider.CompleteAsync(new CompletionRequest(
            "How do I replace the mechanical seal on P-101?",
            Model: "auto",
            ReservationId: "res-1"));

        result.ProviderName.Should().Be(Ollama);
        // A deadline is a transient failure, so it takes the same retries a 503 does.
        factory.Stub.CallsTo(OpenAi).Should().Be(2);
        factory.Stub.CallsTo(Ollama).Should().Be(1);
    }

    [Fact]
    public async Task CompleteAsync_AsksEachProviderForTheModelThatProviderServes()
    {
        using var factory = new ChainFactory(primaryStatus: HttpStatusCode.ServiceUnavailable);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var result = await provider.CompleteAsync(new CompletionRequest(
            "How do I replace the mechanical seal on P-101?",
            Model: "auto",
            ReservationId: "res-1"));

        result.ProviderName.Should().Be(Ollama);
        // The proxy's own id goes to the proxy.
        factory.Stub.RequestsTo(OpenAi).Should().ContainSingle()
            .Which.Model.Should().Be("auto");
        // Ollama is asked for the model it serves, not for "auto".
        factory.Stub.RequestsTo(Ollama).Should().ContainSingle()
            .Which.Model.Should().Be(OllamaModel);
    }

    [Fact]
    public async Task CompleteAsync_WithoutAFallback_GivesUpAtTheDeadlineInsteadOfHanging()
    {
        using var factory = new ChainFactory(primaryHangs: true, withFallback: false);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var stopwatch = Stopwatch.StartNew();
        var act = () => provider.CompleteAsync(new CompletionRequest(
            "How do I replace the mechanical seal on P-101?",
            Model: "auto",
            ReservationId: "res-1"));
        await act.Should().ThrowAsync<InvalidOperationException>();
        stopwatch.Stop();

        stopwatch.Elapsed.Should().BeLessThan(TimeSpan.FromSeconds(15));
        factory.Stub.CallsTo(Ollama).Should().Be(0);
    }

    [Fact]
    public async Task CompleteAsync_WhenTheCallerCancels_DoesNotSpendARetryOrAFallback()
    {
        using var factory = new ChainFactory(primaryHangs: true, maxLlmRetries: 1);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();
        using var cancellation = new CancellationTokenSource();
        await cancellation.CancelAsync();

        var act = () => provider.CompleteAsync(
            new CompletionRequest(
                "How do I replace the mechanical seal on P-101?",
                Model: "auto",
                ReservationId: "res-1"),
            cancellation.Token);

        // The caller giving up is not a provider failure: it is not retried and not fallen back.
        await act.Should().ThrowAsync<OperationCanceledException>();
        factory.Stub.CallsTo(Ollama).Should().Be(0);
    }

    private sealed class ChainFactory(
        HttpStatusCode primaryStatus = HttpStatusCode.OK,
        bool primaryHangs = false,
        int maxLlmRetries = 0,
        bool withFallback = true) : WebApplicationFactory<Program>
    {
        public StubProviderFactory Stub { get; } = new(primaryStatus, primaryHangs);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Llm:DefaultProvider", OpenAi);
            builder.UseSetting("Llm:FallbackProvider", withFallback ? Ollama : string.Empty);
            builder.UseSetting("Llm:OpenAI:ApiKey", "sk-test-key-not-a-real-credential");
            builder.UseSetting("Llm:OpenAI:Model", "auto");
            builder.UseSetting("Llm:Ollama:Model", OllamaModel);
            // One second, so a deadline test costs a second instead of a minute.
            builder.UseSetting("Llm:RequestTimeoutSeconds", "1");
            builder.UseSetting("Agentic:MaxLlmRetries", maxLlmRetries.ToString());
            builder.UseSetting("Agentic:LlmRetryBaseDelayMs", "1");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILLMProviderFactory>();
                services.AddSingleton<ILLMProviderFactory>(Stub);
            });
        }
    }

    private sealed class StubProviderFactory(HttpStatusCode primaryStatus, bool primaryHangs)
        : ILLMProviderFactory
    {
        private readonly Dictionary<string, int> _calls = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<LLMRequest>> _requests = new(StringComparer.Ordinal);

        public int CallsTo(string providerName) =>
            _calls.TryGetValue(providerName, out var count) ? count : 0;

        public IReadOnlyList<LLMRequest> RequestsTo(string providerName) =>
            _requests.TryGetValue(providerName, out var list) ? list : [];

        public ILLMGenerationPort GetProvider(string providerName) =>
            new StubPort(this, providerName, primaryStatus, primaryHangs);

        private sealed class StubPort(
            StubProviderFactory owner,
            string providerName,
            HttpStatusCode primaryStatus,
            bool primaryHangs) : ILLMGenerationPort
        {
            public async Task<LLMResult> CompleteAsync(LLMRequest request, CancellationToken cancellationToken)
            {
                owner._calls[providerName] = owner.CallsTo(providerName) + 1;
                if (!owner._requests.TryGetValue(providerName, out var list))
                {
                    list = [];
                    owner._requests[providerName] = list;
                }

                list.Add(request);

                if (primaryHangs && providerName == OpenAi)
                {
                    // A provider that accepted the connection and never answered.
                    await Task.Delay(Timeout.InfiniteTimeSpan, cancellationToken);
                }

                if (providerName == OpenAi && primaryStatus != HttpStatusCode.OK)
                {
                    throw new ProviderStatusException((int)primaryStatus);
                }

                return new LLMResult(
                    "Isolate and lock out, then set the seal to the 32.0 mm dimension.",
                    null,
                    "stop",
                    10,
                    5,
                    ProviderName: providerName,
                    ModelIdentifier: request.Model,
                    CostUsd: 0m);
            }

            public IAsyncEnumerable<LLMStreamChunk> StreamAsync(
                LLMRequest request,
                CancellationToken cancellationToken) =>
                throw new NotSupportedException();
        }
    }

    /// <summary>
    /// An exception shaped like the one the OpenAI SDK throws on a non-2xx answer: a status code on a
    /// public property, and a type that is none of HttpRequestException, TaskCanceledException or
    /// TimeoutException.
    /// </summary>
    private sealed class ProviderStatusException(int statusCode)
        : Exception($"Provider answered {(HttpStatusCode)statusCode}.")
    {
        public int Status { get; } = statusCode;
    }
}
