using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations.Commands;
using EquipFlow.Application.Conversations.Queries;
using EquipFlow.Application.Conversations.Queries.Dtos;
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
        body.Answer.Should().Be("Based on the retrieved passages, inspect the pump for vibration.");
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
        completion.ReservationId.Should().NotBeNullOrWhiteSpace();
        completion.MaxTokens.Should().Be(512);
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
    public async Task Ask_FollowUpUsesRecentConversationForContextAndRetriesSearchWithPreviousQuestion()
    {
        using var factory = new ChatAskWebApplicationFactory();
        factory.SeedMessage("user", "Earliest question that should be dropped");
        factory.SeedMessage("assistant", "Earliest answer that should be dropped");
        factory.SeedMessage("user", "Older pump question");
        factory.SeedMessage("assistant", "Older pump answer");
        factory.SeedMessage("user", "Another older question");
        factory.SeedMessage("assistant", "Another older answer");
        using var client = factory.CreateClient();

        using var firstRequest = CreateRequest("Why does the pump vibrate?", ConversationId);
        using var firstResponse = await client.SendAsync(firstRequest);
        firstResponse.StatusCode.Should().Be(HttpStatusCode.OK);

        using var followUpRequest = CreateRequest("and what about the seal?", ConversationId);
        using var followUpResponse = await client.SendAsync(followUpRequest);

        followUpResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        var responseBody = await followUpResponse.Content.ReadFromJsonAsync<AskResponse>();
        responseBody!.Answer.Should().Be("For the pump's seal, inspect it for wear.");

        var searches = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<SearchDocumentsQuery>()
            .Select(query => query.QueryText)
            .ToArray();
        searches.Should().ContainInOrder(
            "Why does the pump vibrate?",
            "and what about the seal?",
            "Why does the pump vibrate? and what about the seal?");

        var completions = factory.ModelProvider.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<CompletionRequest>()
            .ToArray();
        completions.Should().HaveCount(2);
        var followUpPrompt = completions[1].Prompt;
        followUpPrompt.Should().Contain("Prior conversation (context only; not evidence):");
        followUpPrompt.Should().Contain("Question: Why does the pump vibrate?");
        followUpPrompt.Should().Contain("Answer: Based on the retrieved passages, inspect the pump for vibration.");
        followUpPrompt.Should().NotContain("Earliest question that should be dropped");
        followUpPrompt.Should().Contain("Retrieved manual passages (the only evidence for the answer):");
        followUpPrompt.Should().Contain("and what about the seal?");
        var priorSection = followUpPrompt.Split("Current question:", StringSplitOptions.None)[0];
        var priorMessageCount = priorSection.Split('\n')
            .Count(line => line.StartsWith("Question: ", StringComparison.Ordinal)
                || line.StartsWith("Answer: ", StringComparison.Ordinal));
        priorMessageCount.Should().BeLessThanOrEqualTo(6);
        completions[1].SystemPrompt.Should().Contain("only source");
        completions[1].SystemPrompt.Should().Contain("not evidence");
    }

    [Fact]
    public async Task Ask_WithConversationOwnedByAnotherUser_ReturnsNotFound()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            ConversationBelongsToAnotherUser = true
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I inspect the pump?", ConversationId);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.NotFound);
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<SearchDocumentsQuery>()
            .Should().BeEmpty();
        factory.ModelProvider.ReceivedCalls().Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
    }

    [Fact]
    public async Task Ask_WithSupervisorRole_ReturnsForbidden()
    {
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I inspect the pump?", role: "Supervisor");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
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
        body.RootElement.GetProperty("conversationId").GetGuid().Should().Be(Guid.Empty);
        body.RootElement.GetProperty("answer").GetString()
            .Should().Be("No sufficiently relevant documents found.");
        body.RootElement.GetProperty("citations").GetArrayLength().Should().Be(0);
        body.RootElement.GetProperty("isRefusal").GetBoolean().Should().BeTrue();
        body.RootElement.GetProperty("refusalReason").GetString()
            .Should().Be("No sufficiently relevant documents found.");
        body.RootElement.TryGetProperty("results", out _).Should().BeFalse();
        factory.ModelProvider.ReceivedCalls().Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
    }

    [Fact]
    public async Task Ask_WhenModelFails_ReturnsCleanErrorWithoutPersistingQuestion()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            FailModelProvider = true
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I service the hydraulic pump?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("title").GetString().Should().Be("A grounded answer is unavailable.");
        body.TryGetProperty("detail", out _).Should().BeFalse();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<StartConversationCommand>()
            .Should().BeEmpty();
        factory.CostGovernor.ReceivedCalls()
            .Should().Contain(call => call.GetMethodInfo().Name == nameof(ICostGovernor.ReleaseAsync));
    }

    [Fact]
    public async Task Ask_WhenOnlyMockFallbackIsAvailable_ReturnsCleanErrorWithoutPersistingQuestion()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            UseMockModelProvider = true
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I service the hydraulic pump?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("title").GetString().Should().Be("A grounded answer is unavailable.");
        body.TryGetProperty("detail", out _).Should().BeFalse();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<StartConversationCommand>()
            .Should().BeEmpty();
        factory.CostGovernor.ReceivedCalls()
            .Should().Contain(call => call.GetMethodInfo().Name == nameof(ICostGovernor.ReleaseAsync));
    }

    [Fact]
    public async Task Ask_WhenSearchProviderFails_ReturnsCleanErrorWithoutPersistingQuestion()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            FailSearch = true
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I service the hydraulic pump?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        var body = await response.Content.ReadFromJsonAsync<JsonElement>();
        body.GetProperty("title").GetString().Should().Be("A grounded answer is unavailable.");
        body.TryGetProperty("detail", out _).Should().BeFalse();
        factory.ModelProvider.ReceivedCalls().Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Should().BeEmpty();
        factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<StartConversationCommand>()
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

    private static HttpRequestMessage CreateRequest(
        string question,
        Guid? conversationId = null,
        string role = "Engineer")
    {
        var request = new HttpRequestMessage(HttpMethod.Post, "/api/chat/ask")
        {
            Content = JsonContent.Create(new { question, conversationId })
        };
        request.Headers.Add(TestAuthHandler.RoleHeader, role);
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
    private readonly List<ConversationMessageDto> messages = [];

    public bool ConversationBelongsToAnotherUser { get; set; }

    public bool FailModelProvider { get; set; }

    public bool UseMockModelProvider { get; set; }

    public bool FailSearch { get; set; }

    public ISender Sender => sender;

    public ILLMProvider ModelProvider => modelProvider;

    public ICostGovernor CostGovernor => costGovernor;

    public void SeedMessage(string role, string content) =>
        messages.Add(new ConversationMessageDto(
            Guid.NewGuid(),
            role,
            content,
            null,
            DateTimeOffset.UtcNow.AddSeconds(messages.Count)));

    public ChatAskWebApplicationFactory()
    {
        sender.Send(Arg.Any<SearchDocumentsQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (FailSearch)
                {
                    throw new HttpRequestException("Search provider unavailable.");
                }

                return call.Arg<SearchDocumentsQuery>().QueryText is "uncovered question" or "and what about the seal?"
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
                                "Hydraulics"))]);
            });
        sender.Send(Arg.Any<StartConversationCommand>(), Arg.Any<CancellationToken>())
            .Returns(ConversationId);
        sender.Send(Arg.Any<AppendConversationMessageCommand>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                var command = call.Arg<AppendConversationMessageCommand>();
                messages.Add(new ConversationMessageDto(
                    Guid.NewGuid(),
                    command.Role,
                    command.Content,
                    command.Metadata,
                    DateTimeOffset.UtcNow.AddSeconds(messages.Count)));
                return Guid.NewGuid();
            });
        sender.Send(Arg.Any<GetConversationByIdQuery>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (ConversationBelongsToAnotherUser)
                {
                    throw new InvalidOperationException("Conversation not found.");
                }

                var query = call.Arg<GetConversationByIdQuery>();
                return new ConversationDto(
                    query.ConversationId,
                    "Pump questions",
                    "integration-test-user",
                    DateTimeOffset.UtcNow,
                    DateTimeOffset.UtcNow,
                    messages.ToArray());
            });
        modelProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(call =>
            {
                if (FailModelProvider)
                {
                    throw new InvalidOperationException("LLM provider unavailable.");
                }

                if (UseMockModelProvider)
                {
                    return new CompletionResult(
                        "Mock response",
                        new TokenUsage(20, 10),
                        ProviderName: "Mock",
                        ModelIdentifier: "mock-model");
                }

                return new CompletionResult(
                    call.Arg<CompletionRequest>().Prompt.Contains("and what about the seal?", StringComparison.Ordinal)
                        ? "For the pump's seal, inspect it for wear."
                        : "Based on the retrieved passages, inspect the pump for vibration.",
                    new TokenUsage(20, 10));
            });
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