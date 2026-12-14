using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Domain.Search;
using EquipFlow.WebApi.IntegrationTests;
using FluentAssertions;
using MediatR;
using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Hosting;
using NSubstitute;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Endpoints;

public sealed class ChatAskEndpointTests
{
    private static readonly Guid ConversationId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    [Fact]
    public async Task Ask_WithRelevantPassages_ReturnsAnswerAndPersistsCitationsAndMessages()
    {
        const string question = "How do I service the hydraulic pump and inspect the return filter safely?";
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest(question);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body.Should().NotBeNull();
        body!.ConversationId.Should().Be(ConversationId);
        body.Answer.Should().Be("Isolate the pump, then inspect the hydraulic lines.");
        body.Citations.Should().ContainSingle().Which.Should().Be(
            new AskCitation("Pump Maintenance Manual", "Hydraulics", 12));

        var messages = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .ToArray();
        messages.Should().HaveCount(2);
        messages[0].Role.Should().Be("user");
        messages[0].Content.Should().Be(question);
        messages[1].Role.Should().Be("assistant");
        messages[1].Content.Should().Be(body.Answer);
        using var metadata = JsonDocument.Parse(messages[1].Metadata!);
        metadata.RootElement.GetProperty("citations")[0].GetProperty("documentTitle")
            .GetString().Should().Be("Pump Maintenance Manual");
        metadata.RootElement.GetProperty("citations")[0].GetProperty("section")
            .GetString().Should().Be("Hydraulics");
        metadata.RootElement.GetProperty("citations")[0].GetProperty("page")
            .GetInt32().Should().Be(12);

        var startConversation = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<StartConversationCommand>()
            .Single();
        startConversation.Title.Should().Be(question[..50]);

        var completion = factory.ModelProvider.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<CompletionRequest>()
            .Single();
        completion.Prompt.Should().Contain("Hydraulic pump maintenance procedure.");
        completion.Prompt.Should().Contain(question);
        completion.Prompt.Should().NotContain("Pump Maintenance Manual");
        completion.SystemPrompt.Should().Contain("only");
        completion.SystemPrompt.Should().Contain("passages");
        completion.SystemPrompt.Should().Contain("general knowledge");
    }

    [Fact]
    public async Task Ask_WithoutAuthentication_ReturnsUnauthorized()
    {
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat/ask")
        {
            Content = JsonContent.Create(new { question = "How do I service the hydraulic pump?" })
        };

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        factory.Sender.ReceivedCalls().Should().BeEmpty();
    }

    [Fact]
    public async Task Ask_WithoutRelevantPassages_ReturnsSearchRefusalWithoutCallingModelOrStoringMessages()
    {
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("uncovered question");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("isRefusal").GetBoolean().Should().BeTrue();
        body.RootElement.GetProperty("refusalReason").GetString()
            .Should().Be("No sufficiently relevant documents found.");
        body.RootElement.GetProperty("results").GetArrayLength().Should().Be(0);
        factory.ModelProvider.ReceivedCalls().Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
    }

    [Fact]
    public async Task Ask_WithExhaustedAllowance_Returns402WithoutStoringMessages()
    {
        using var factory = new ChatAskWebApplicationFactory();
        factory.CostGovernor.EstimateAndReserveAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<string?>())
            .Returns(CostGovernorResult.Blocked(0m, 0m));
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I service the hydraulic pump?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.PaymentRequired);
        factory.ModelProvider.ReceivedCalls().Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
    }

    private static HttpRequestMessage CreateRequest(string question)
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat/ask")
        {
            Content = JsonContent.Create(new { question })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, "Engineer");
        return request;
    }

    private sealed record AskResponse(
        Guid ConversationId,
        string Answer,
        IReadOnlyList<AskCitation> Citations);

    private sealed record AskCitation(string DocumentTitle, string? Section, int? Page);
}

public sealed class ChatAskWebApplicationFactory : WebApplicationFactory<Program>
{
    private static readonly Guid ConversationId = Guid.Parse("33333333-3333-3333-3333-333333333333");
    private readonly ISender sender = Substitute.For<ISender>();
    private readonly ILLMProvider modelProvider = Substitute.For<ILLMProvider>();
    private readonly ICostGovernor costGovernor = Substitute.For<ICostGovernor>();

    public ISender Sender => sender;

    public ILLMProvider ModelProvider => modelProvider;

    public ICostGovernor CostGovernor => costGovernor;

    public ChatAskWebApplicationFactory()
    {
        sender.Send(Arg.Any<SearchDocumentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(call => call.Arg<SearchDocumentsQuery>().QueryText == "uncovered question"
                ? SearchDocumentsQueryResult.Refused("No sufficiently relevant documents found.")
                : SearchDocumentsQueryResult.Success(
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
                            "Hydraulics"))]));
        sender.Send(Arg.Any<StartConversationCommand>(), Arg.Any<CancellationToken>())
            .Returns(ConversationId);
        sender.Send(Arg.Any<AppendConversationMessageCommand>(), Arg.Any<CancellationToken>())
            .Returns(_ => Guid.NewGuid());
        modelProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(new CompletionResult(
                "Isolate the pump, then inspect the hydraulic lines.",
                new TokenUsage(20, 10)));
        costGovernor.EstimateAndReserveAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<string?>())
            .Returns(CostGovernorResult.Reserved(Guid.NewGuid(), "gpt-4o-mini", 0.001m, 1m));
        costGovernor.ReconcileAsync(
                Arg.Any<string>(),
                Arg.Any<string>(),
                Arg.Any<EquipFlow.Domain.Budget.ValueObjects.TokenUsage>(),
                Arg.Any<string>(),
                Arg.Any<string?>(),
                Arg.Any<CancellationToken>())
            .Returns(true);
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        builder.UseEnvironment("Testing");
        builder.ConfigureTestServices(services =>
        {
            services.AddAuthentication(options =>
            {
                options.DefaultAuthenticateScheme = TestAuthHandler.TestScheme;
                options.DefaultChallengeScheme = TestAuthHandler.TestScheme;
            }).AddScheme<AuthenticationSchemeOptions, TestAuthHandler>(
                TestAuthHandler.TestScheme,
                _ => { });

            services.RemoveAll<ISender>();
            services.AddSingleton(sender);
            services.RemoveAll<ILLMProvider>();
            services.AddSingleton(modelProvider);
            services.RemoveAll<ICostGovernor>();
            services.AddSingleton(costGovernor);
            services.RemoveAll<IHostedService>();
        });
    }
}