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
/// The retry and fallback path in ConfiguredLlmProvider, driven through the real registration, so the
/// classification of a provider failure is tested where it actually runs rather than in isolation.
/// </summary>
public sealed class LlmProviderFallbackTests
{
    private const string Primary = "Flaky";
    private const string Fallback = "Healthy";

    [Fact]
    public async Task CompleteAsync_RetriesA502AndFallsBackToTheNextProvider()
    {
        using var factory = new FallbackFactory(HttpStatusCode.BadGateway);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var result = await provider.CompleteAsync(new CompletionRequest("Diagnose P-101.", ReservationId: "res-1"));

        result.ProviderName.Should().Be(Fallback);
        // One attempt plus MaxLlmRetries, then the next provider answers.
        factory.Stub.CallsTo(Primary).Should().Be(2);
        factory.Stub.CallsTo(Fallback).Should().Be(1);
    }

    [Fact]
    public async Task CompleteAsync_RetriesA429AndFallsBackToTheNextProvider()
    {
        using var factory = new FallbackFactory(HttpStatusCode.TooManyRequests);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var result = await provider.CompleteAsync(new CompletionRequest("Diagnose P-101.", ReservationId: "res-1"));

        result.ProviderName.Should().Be(Fallback);
        factory.Stub.CallsTo(Primary).Should().Be(2);
        factory.Stub.CallsTo(Fallback).Should().Be(1);
    }

    [Fact]
    public async Task CompleteAsync_ForwardsTheModelTheRequestNamesToTheProvider()
    {
        using var factory = new FallbackFactory(HttpStatusCode.OK);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        await provider.CompleteAsync(new CompletionRequest(
            "Diagnose P-101.",
            Model: "gpt-4o-mini",
            ReservationId: "res-1"));

        // The request's model has to survive ConfiguredLlmProvider.BuildRequest, which is the hop
        // where it used to be dropped: without it the adapter always called the configured model.
        factory.Stub.RequestsTo(Primary).Should().ContainSingle()
            .Which.Model.Should().Be("gpt-4o-mini");
    }

    [Theory]
    [InlineData(HttpStatusCode.BadRequest)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.Forbidden)]
    public async Task CompleteAsync_DoesNotRetryA4xxAndDoesNotFallBack(HttpStatusCode status)
    {
        using var factory = new FallbackFactory(status);
        using var scope = factory.Services.CreateScope();
        var provider = scope.ServiceProvider.GetRequiredService<ILLMProvider>();

        var act = () => provider.CompleteAsync(new CompletionRequest("Diagnose P-101.", ReservationId: "res-1"));

        await act.Should().ThrowAsync<ProviderStatusException>();
        factory.Stub.CallsTo(Primary).Should().Be(1);
        factory.Stub.CallsTo(Fallback).Should().Be(0);
    }

    private sealed class FallbackFactory(HttpStatusCode primaryStatus) : WebApplicationFactory<Program>
    {
        public StubProviderFactory Stub { get; } = new(primaryStatus);

        protected override void ConfigureWebHost(IWebHostBuilder builder)
        {
            builder.UseEnvironment("Testing");
            builder.UseSetting("Llm:DefaultProvider", Primary);
            builder.UseSetting("Llm:FallbackProvider", Fallback);
            builder.UseSetting("Agentic:MaxLlmRetries", "1");
            builder.UseSetting("Agentic:LlmRetryBaseDelayMs", "1");

            builder.ConfigureTestServices(services =>
            {
                services.RemoveAll<ILLMProviderFactory>();
                services.AddSingleton<ILLMProviderFactory>(Stub);
            });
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

    private sealed class StubProviderFactory(HttpStatusCode primaryStatus) : ILLMProviderFactory
    {
        private readonly Dictionary<string, int> _calls = new(StringComparer.Ordinal);
        private readonly Dictionary<string, List<LLMRequest>> _requests = new(StringComparer.Ordinal);

        public IReadOnlyList<LLMRequest> RequestsTo(string providerName) =>
            _requests.TryGetValue(providerName, out var list) ? list : [];

        internal void Record(string providerName, LLMRequest request)
        {
            if (!_requests.TryGetValue(providerName, out var list))
            {
                list = [];
                _requests[providerName] = list;
            }

            list.Add(request);
        }

        public int CallsTo(string providerName) =>
            _calls.TryGetValue(providerName, out var count) ? count : 0;

        public ILLMGenerationPort GetProvider(string providerName) =>
            new StubPort(this, providerName, primaryStatus);

        private sealed class StubPort(StubProviderFactory owner, string providerName, HttpStatusCode primaryStatus)
            : ILLMGenerationPort
        {
            public Task<LLMResult> CompleteAsync(LLMRequest request, CancellationToken cancellationToken)
            {
                owner._calls[providerName] = owner.CallsTo(providerName) + 1;
                owner.Record(providerName, request);

                if (providerName == Primary && primaryStatus != HttpStatusCode.OK)
                {
                    throw new ProviderStatusException((int)primaryStatus);
                }

                return Task.FromResult(new LLMResult(
                    "Check the pump bearings.",
                    null,
                    "stop",
                    10,
                    5,
                    ProviderName: Fallback));
            }

            public IAsyncEnumerable<LLMStreamChunk> StreamAsync(LLMRequest request, CancellationToken cancellationToken) =>
                throw new NotSupportedException();
        }
    }
}
