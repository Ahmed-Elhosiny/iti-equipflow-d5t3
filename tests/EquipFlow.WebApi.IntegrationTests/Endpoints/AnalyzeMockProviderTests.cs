using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using FluentAssertions;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class AnalyzeMockProviderTests : IClassFixture<MockProviderWebApplicationFactory>
{
    private readonly HttpClient client;

    public AnalyzeMockProviderTests(MockProviderWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Analyze_WhenAnyCompletionComesFromMockProvider_Returns503WithNoDiagnosis()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ai/analyze")
        {
            Content = JsonContent.Create(new
            {
                symptomDescription = "Pump P-101 is overheating and vibrating",
                equipmentIdHint = "P-101"
            })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);

        var raw = await response.Content.ReadAsStringAsync();
        using var document = JsonDocument.Parse(raw);
        var body = document.RootElement;

        body.GetProperty("title").GetString().Should().Be("A grounded answer is unavailable.");
        body.GetProperty("detail").GetString().Should().Contain("no diagnosis was produced");

        // Nothing that looks like a result may come back with it.
        body.TryGetProperty("draft", out _).Should().BeFalse();
        body.TryGetProperty("diagnosticPlan", out _).Should().BeFalse();
        body.GetProperty("status").GetInt32().Should().Be(503);
    }

    [Fact]
    public async Task Analyze_AsSupervisor_ReachesTheDiagnosisPath()
    {
        // The supervisor runs the diagnosis. This provider reports Mock, so the answer is the
        // provider refusal, not a role refusal.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ai/analyze")
        {
            Content = JsonContent.Create(new
            {
                symptomDescription = "Pump P-101 is overheating and vibrating",
                equipmentIdHint = "P-101"
            })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, "Supervisor");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
    }

    [Fact]
    public async Task Analyze_AsManager_Returns403()
    {
        // The manager has no tools.
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/ai/analyze")
        {
            Content = JsonContent.Create(new
            {
                symptomDescription = "Pump P-101 is overheating and vibrating",
                equipmentIdHint = "P-101"
            })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, "Manager");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }
}

/// <summary>
/// The base test factory swaps in a provider that reports no provider name. This one reports
/// "Mock", which is what the real mock adapter reports, so the refusal path can be exercised.
/// </summary>
public sealed class MockProviderWebApplicationFactory : EquipFlowWebApplicationFactory
{
    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        base.ConfigureWebHost(builder);
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<ILLMProvider>();
            services.AddScoped<ILLMProvider, MockNamedLlmProvider>();
        });
    }
}

public sealed class MockNamedLlmProvider : MockLlmProvider
{
    private readonly MockLlmProvider inner = new();

    public override async Task<CompletionResult> CompleteAsync(
        CompletionRequest request,
        CancellationToken cancellationToken = default)
    {
        var result = await inner.CompleteAsync(request, cancellationToken);
        return result with { ProviderName = "Mock", ModelIdentifier = "mock-model" };
    }
}
