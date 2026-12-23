using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Domain.Search;
using EquipFlow.WebApi.IntegrationTests.Documents;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using NSubstitute;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class SearchEndpointTests : IClassFixture<SearchWebApplicationFactory>
{
    private readonly HttpClient client;

    public SearchEndpointTests(SearchWebApplicationFactory factory)
    {
        client = factory.CreateClient();
    }

    [Fact]
    public async Task Search_WithAuthorizedRole_ReturnsResultsAndCitations()
    {
        using var request = CreateRequest("hydraulic pump", "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.IsRefusal.Should().BeFalse();
        body.RefusalReason.Should().BeNull();
        var result = body.Results.Should().ContainSingle().Subject;
        result.Content.Should().Be("Hydraulic pump maintenance procedure.");
        result.Score.Should().Be(0.92);
        result.Rank.Should().Be(1);
        result.Citation.DocumentTitle.Should().Be("Pump Maintenance Manual");
        result.Citation.Page.Should().Be(12);
        result.Citation.Section.Should().Be("Hydraulics");
    }

    [Fact]
    public async Task Search_WhenHistoryIsAskedFor_RecordsTheQuestionAndTheQuotedPassage()
    {
        using var factory = new SearchWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("hydraulic pump", "Engineer", recordHistory: true);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);

        var commands = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .ToArray();

        var started = commands.OfType<StartConversationCommand>().Single();
        started.Title.Should().Be("hydraulic pump");

        var appended = commands.OfType<AppendConversationMessageCommand>().ToArray();
        appended.Should().HaveCount(2);
        appended[0].Role.Should().Be("user");
        appended[0].Content.Should().Be("hydraulic pump");
        appended[1].Role.Should().Be("assistant");
        appended[1].Content.Should().Be("Hydraulic pump maintenance procedure.");
        appended[1].Metadata.Should().Contain("Pump Maintenance Manual");
    }

    [Fact]
    public async Task Search_WithoutHistoryAskedFor_RecordsNothing()
    {
        // The diagnose screen and the evaluation harness read passages through this same route.
        using var factory = new SearchWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("hydraulic pump", "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        _ = factory.Sender.DidNotReceive().Send(
            Arg.Any<StartConversationCommand>(),
            Arg.Any<CancellationToken>());
        _ = factory.Sender.DidNotReceive().Send(
            Arg.Any<AppendConversationMessageCommand>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_WhenApplicationRefuses_ReturnsRefusalPayload()
    {
        using var request = CreateRequest("missing manual", "Technician");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.IsRefusal.Should().BeTrue();
        body.Results.Should().BeEmpty();
        body.RefusalReason.Should().Be("No sufficiently relevant documents found.");
    }

    [Fact]
    public async Task Search_WithoutAuthorization_ReturnsUnauthorized()
    {
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/search")
        {
            Content = JsonContent.Create(new { queryText = "hydraulic pump", topK = 3 })
        };

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
    }

    [Fact]
    public async Task Search_WithUnauthorizedRole_ReturnsForbidden()
    {
        using var request = CreateRequest("hydraulic pump", "ReadOnly");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task Search_ReturnsASummaryAboveTheQuoteAndLeavesThePassagesAlone()
    {
        using var factory = new SearchWebApplicationFactory
        {
            SummaryText = "Inspect the pump for vibration and service it as the procedure says."
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("hydraulic pump", "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.Summary.Should().Be("Inspect the pump for vibration and service it as the procedure says.");
        body.Results.Should().ContainSingle().Which.Content.Should().Be("Hydraulic pump maintenance procedure.");
        await factory.ModelProvider.Received(1).CompleteAsync(
            Arg.Is<CompletionRequest>(completion => completion.SystemPrompt.Contains("You summarise")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_WhenTheSummaryInventsAFigure_ThrowsTheSummaryAwayAndKeepsThePassages()
    {
        // The passage carries no figure at all, so any number in the summary was invented.
        using var factory = new SearchWebApplicationFactory
        {
            SummaryText = "Tighten the casing bolts to 45.0 Nm before the first run."
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("hydraulic pump", "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.Summary.Should().BeNull();
        body.Results.Should().ContainSingle().Which.Content.Should().Be("Hydraulic pump maintenance procedure.");
    }

    [Fact]
    public async Task Search_WhenTheQuestionIsRefused_ReturnsNoSummaryAndCallsNoSummariser()
    {
        using var factory = new SearchWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("missing manual", "Technician");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.IsRefusal.Should().BeTrue();
        body.Summary.Should().BeNull();
        await factory.ModelProvider.DidNotReceive().CompleteAsync(
            Arg.Any<CompletionRequest>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Search_WhenTheBudgetRefusesTheSummary_StillReturnsThePassages()
    {
        using var factory = new SearchWebApplicationFactory
        {
            BlockSummaryReservation = true,
            SummaryText = "Inspect the pump for vibration."
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("hydraulic pump", "Engineer");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<SearchResponse>();
        body.Should().NotBeNull();
        body!.Summary.Should().BeNull();
        body.Results.Should().ContainSingle().Which.Content.Should().Be("Hydraulic pump maintenance procedure.");
    }

    private static HttpRequestMessage CreateRequest(string queryText, string role, bool recordHistory = false)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/search")
        {
            Content = JsonContent.Create(new { queryText, topK = 3, recordHistory })
        };
        request.Headers.Authorization = new AuthenticationHeaderValue(
            JwtBearerDefaults.AuthenticationScheme,
            "test-token");
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
        return request;
    }

    private sealed record SearchResponse(
        IReadOnlyList<SearchResultResponse> Results,
        bool IsRefusal,
        string? RefusalReason,
        string? Summary = null);

    private sealed record SearchResultResponse(
        Guid ChunkId,
        Guid DocumentId,
        string Content,
        double Score,
        int Rank,
        CitationResponse Citation);

    private sealed record CitationResponse(
        Guid DocumentId,
        string DocumentTitle,
        int? Page,
        string? Section);
}

public sealed class SearchWebApplicationFactory : WebApplicationFactory<Program>
{
    private const string SigningKey = "equipflow-integration-test-signing-key-2026";
    private const string Issuer = "equipflow-integration-tests";
    private const string Audience = "equipflow-api";

    private readonly ILLMProvider modelProvider = Substitute.For<ILLMProvider>();
    private readonly ISender sender = Substitute.For<ISender>();
    private readonly ICostGovernor costGovernor = Substitute.For<ICostGovernor>();

    /// <summary>
    /// What the summary call returns. The summary call is the only model call the search path makes.
    /// </summary>
    public string? SummaryText { get; set; }

    /// <summary>
    /// Refuses the summary's reservation, so the passages have to come back without a summary.
    /// </summary>
    public bool BlockSummaryReservation { get; set; }

    public ILLMProvider ModelProvider => modelProvider;

    /// <summary>The mediator the search endpoint sends its commands through.</summary>
    public ISender Sender => sender;

    public ICostGovernor CostGovernor => costGovernor;

    public SearchWebApplicationFactory()
    {
        modelProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(call => new CompletionResult(
                SummaryText ?? "Inspect the pump for vibration.",
                new TokenUsage(15, 12),
                ModelIdentifier: "gpt-4o-mini"));

        costGovernor.EstimateAndReserveAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<string?>())
            .Returns(_ => BlockSummaryReservation
                ? CostGovernorResult.Blocked(0.001m, 0m)
                : CostGovernorResult.Reserved(Guid.NewGuid(), "gpt-4o-mini", 0.001m, 1m));

        costGovernor.ReconcileAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<EquipFlow.Domain.Budget.ValueObjects.TokenUsage>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureAppConfiguration((_, configuration) =>
        {
            configuration.AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:SigningKey"] = SigningKey,
                ["Authentication:Issuer"] = Issuer,
                ["Authentication:Audience"] = Audience
            });
        });
        builder.ConfigureTestServices(services =>
        {
            services.RemoveAll<IConfigureOptions<AuthenticationOptions>>();
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = JwtBearerDefaults.AuthenticationScheme;
                options.DefaultChallengeScheme = JwtBearerDefaults.AuthenticationScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                JwtBearerDefaults.AuthenticationScheme,
                _ => { });

            services.RemoveAll<ISender>();

            sender.Send(
                    Arg.Is<SearchDocumentsQuery>(query => query.QueryText == "hydraulic pump"),
                    Arg.Any<CancellationToken>())
                .Returns(SearchDocumentsQueryResult.Success(
                [
                    SearchResult.Create(
                        Guid.Parse("11111111-1111-1111-1111-111111111111"),
                        Guid.Parse("22222222-2222-2222-2222-222222222222"),
                        "Hydraulic pump maintenance procedure.",
                        0.92,
                        1,
                        EquipFlow.Domain.Search.Citation.Create(
                            Guid.Parse("22222222-2222-2222-2222-222222222222"),
                            "Pump Maintenance Manual",
                            12,
                            "Hydraulics"))
                ]));
            sender.Send(
                    Arg.Is<SearchDocumentsQuery>(query => query.QueryText == "missing manual"),
                    Arg.Any<CancellationToken>())
                .Returns(SearchDocumentsQueryResult.Refused("No sufficiently relevant documents found."));

            services.AddSingleton<ISender>(sender);

            services.RemoveAll<ILLMProvider>();
            services.AddSingleton(modelProvider);
            services.RemoveAll<ICostGovernor>();
            services.AddSingleton(costGovernor);
        });
    }
}
