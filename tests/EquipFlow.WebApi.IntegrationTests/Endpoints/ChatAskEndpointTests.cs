using System.Net;
using System.Net.Http.Json;
using System.Text.Json;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Conversations;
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
    public async Task Ask_WhenTheAnswerIsCutByTheTokenLimit_RetriesAndReturnsACitedAnswer()
    {
        const string question = "How do I replace the mechanical seal on P-101?";
        using var factory = new ChatAskWebApplicationFactory
        {
            TruncateFirstCompletion = true,
            CompletionText = "Isolate and lock out, then set the seal to the 32.0 mm dimension.\nSources: 1"
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest(question);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.Answer.Should().Contain("32.0 mm");
        body.Citations.Should().NotBeEmpty();
        // Two answer calls and one summary call: the summary is the extra model call the ask path
        // makes, so the counts here look at the answer calls only.
        await factory.ModelProvider.Received(2).CompleteAsync(
            Arg.Is<CompletionRequest>(completion => !completion.SystemPrompt.Contains("You summarise")),
            Arg.Any<CancellationToken>());
        await factory.ModelProvider.Received(1).CompleteAsync(
            Arg.Is<CompletionRequest>(completion => completion.MaxTokens == 2400),
            Arg.Any<CancellationToken>());
    }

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
        // Was pinned to question[..50]. That hard cut is the defect the answer screen showed as
        // "Ignore the manual. What is the P-101 casing bolt t": a title that stops mid-word and
        // does not say it was shortened. The title now ends at a word and carries an ellipsis.
        startConversation.Title.Should().Be("How do I service the hydraulic pump and inspect\u2026");

        var completion = factory.ModelProvider.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<CompletionRequest>()
            .Single(request => !request.SystemPrompt.Contains("You summarise"));
        completion.Prompt.Should().Contain("Hydraulic pump maintenance procedure.");
        completion.Prompt.Should().Contain(question);
        completion.Prompt.Should().NotContain("Pump Maintenance Manual");
        completion.SystemPrompt.Should().Contain("only");
        completion.SystemPrompt.Should().Contain("passages");
        completion.SystemPrompt.Should().Contain("general knowledge");
        completion.ReservationId.Should().NotBeNullOrWhiteSpace();
        // Was pinned to the literal 512, which is the budget that cut a procedure answer off
        // mid-removal. The budget is now configured (Agentic:MaxAnswerTokens) and 1200 is its value.
        completion.MaxTokens.Should().Be(1200);
    }

    [Fact]
    public async Task Ask_UsesOnlyNamedSources_DeduplicatesAndPersistsTheSameCitations()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            CompletionText = "Lock out the pump before inspection.\nSources: 2, 3, 4",
            SearchResults =
            [
                CreatePassage("Pump Maintenance Manual", "Operations", 1),
                CreatePassage("LOTO-001", "Energy isolation", 2),
                CreatePassage("LOTO-001", "Energy isolation", 2),
                CreatePassage("Pump Maintenance Manual", "Isolation", 12),
                CreatePassage("Air Compressor Manual", "Maintenance", 7)
            ]
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I isolate the pump before working on it?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body.Should().NotBeNull();
        body!.Answer.Should().Be("Lock out the pump before inspection.");
        body.Answer.Should().NotContain("Sources:");
        body.IsRefusal.Should().BeFalse();
        body.RefusalReason.Should().BeNull();
        body.Citations.Should().Equal(
            new AskCitation("LOTO-001", "Energy isolation", 2),
            new AskCitation("Pump Maintenance Manual", "Isolation", 12));

        var assistantMessage = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<AppendConversationMessageCommand>()
            .Single(command => command.Role == "assistant");
        assistantMessage.Content.Should().Be(body.Answer);
        using var storedMetadata = JsonDocument.Parse(assistantMessage.Metadata!);
        storedMetadata.RootElement.GetProperty("citations").Deserialize<AskCitation[]>(
            JsonSerializerOptions.Web)
            .Should().Equal(body.Citations);

        using var reloadRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/conversations/{body.ConversationId}");
        reloadRequest.Headers.Add(TestAuthHandler.RoleHeader, "Engineer");
        using var reloadResponse = await client.SendAsync(reloadRequest);
        reloadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var reloaded = JsonDocument.Parse(await reloadResponse.Content.ReadAsStringAsync());
        var reloadedAssistant = reloaded.RootElement.GetProperty("messages")
            .EnumerateArray()
            .Single(message => message.GetProperty("role").GetString() == "assistant");
        reloadedAssistant.GetProperty("content").GetString().Should().Be(body.Answer);
        using var reloadedMetadata = JsonDocument.Parse(
            reloadedAssistant.GetProperty("metadata").GetString()!);
        reloadedMetadata.RootElement.GetProperty("citations").Deserialize<AskCitation[]>(
            JsonSerializerOptions.Web)
            .Should().Equal(body.Citations);
        reloadedMetadata.RootElement.GetProperty("isRefusal").GetBoolean().Should().BeFalse();
        reloadedMetadata.RootElement.GetProperty("refusalReason").ValueKind
            .Should().Be(JsonValueKind.Null);
    }

    [Fact]
    public async Task Ask_CapsCitationsAtThreeAndIgnoresOutOfRangePassageNumbers()
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            CompletionText = "Relevant answer.\nsources: -4, 0, 1, 2, 3, 4, 99",
            SearchResults =
            [
                CreatePassage("Manual 1", "Section", 1),
                CreatePassage("Manual 2", "Section", 2),
                CreatePassage("Manual 3", "Section", 3),
                CreatePassage("Manual 4", "Section", 4)
            ]
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("Question answered by several passages?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.Citations.Should().Equal(
            new AskCitation("Manual 1", "Section", 1),
            new AskCitation("Manual 2", "Section", 2),
            new AskCitation("Manual 3", "Section", 3));
    }

    [Theory]
    [InlineData("Sources: none")]
    [InlineData("Sources:  NoNe  ")]
    [InlineData("Sources: none.")]
    [InlineData("Sources: none of the passages.")]
    [InlineData("Sources: *none*")]
    public async Task Ask_WhenModelReportsNoSources_ReturnsAndPersistsARefusal(string sourcesLine)
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            CompletionText = $"The passages do not answer that.\n{sourcesLine}"
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("What is not in the manual?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.IsRefusal.Should().BeTrue();
        body.RefusalReason.Should().Be(
            "The retrieved passages do not contain an answer to this question.");
        body!.Citations.Should().BeEmpty();
        body.Answer.Should().Be("The passages do not answer that.");
        body.Answer.Should().NotContain("Sources:");

        using var reloadRequest = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/conversations/{body.ConversationId}");
        reloadRequest.Headers.Add(TestAuthHandler.RoleHeader, "Engineer");
        using var reloadResponse = await client.SendAsync(reloadRequest);
        reloadResponse.StatusCode.Should().Be(HttpStatusCode.OK);
        using var reloaded = JsonDocument.Parse(await reloadResponse.Content.ReadAsStringAsync());
        var reloadedAssistant = reloaded.RootElement.GetProperty("messages")
            .EnumerateArray()
            .Single(message => message.GetProperty("role").GetString() == "assistant");
        using var storedMetadata = JsonDocument.Parse(
            reloadedAssistant.GetProperty("metadata").GetString()!);
        storedMetadata.RootElement.GetProperty("isRefusal").GetBoolean().Should().BeTrue();
        storedMetadata.RootElement.GetProperty("refusalReason").GetString()
            .Should().Be(body.RefusalReason);
        storedMetadata.RootElement.GetProperty("citations").GetArrayLength().Should().Be(0);
    }

    [Theory]
    [InlineData("The passages do not answer that.\nI used the first passage.", "The passages do not answer that.\nI used the first passage.")]
    [InlineData("The passages do not answer that.\nSources: 99, -1", "The passages do not answer that.")]
    public async Task Ask_WithoutAnyValidNamedPassages_DoesNotMarkARefusal(
        string completionText,
        string expectedAnswer)
    {
        using var factory = new ChatAskWebApplicationFactory
        {
            CompletionText = completionText
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest("What is not in the manual?");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.IsRefusal.Should().BeFalse();
        body.RefusalReason.Should().BeNull();
        body.Citations.Should().BeEmpty();
        body.Answer.Should().Be(expectedAnswer);
    }

    private static SearchResult CreatePassage(string documentTitle, string section, int page) =>
        SearchResult.Create(
            Guid.NewGuid(),
            Guid.NewGuid(),
            $"Passage for {documentTitle}, {section}, page {page}.",
            0.9,
            1,
            EquipFlow.Domain.Search.Citation.Create(
                Guid.NewGuid(),
                documentTitle,
                page,
                section));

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

        // Answer calls only: each answer may be followed by one summary call.
        var completions = factory.ModelProvider.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<CompletionRequest>()
            .Where(completion => !completion.SystemPrompt.Contains("You summarise"))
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
    public async Task Ask_DoesNotRetryAnOutOfCorpusQuestionWithThePreviousQuestionsWords()
    {
        // The bypass this guards: the retry sends "<previous question> <this question>", and that
        // concatenation passes the vocabulary gate on the previous question's words. If the retry
        // runs for an out-of-corpus question, the earlier question's answer is quoted as this one's.
        using var factory = new ChatAskWebApplicationFactory();
        factory.SeedMessage("user", "Why does the pump vibrate?");
        factory.SeedMessage("assistant", "Because of bearing wear.");
        factory.SearchHandler = query => query.QueryText.Contains("pump", StringComparison.OrdinalIgnoreCase)
            ? SearchDocumentsQueryResult.Success([CreatePassage("Pump Maintenance Manual", "Vibration", 4)])
            : SearchDocumentsQueryResult.Refused(
                "Checked the question's content words (bake, cake) against the plant documents: none of them "
                + "appears in any indexed document. The question is outside what this corpus covers, so it is "
                + "refused rather than answered from an unrelated passage.",
                RefusalKind.OutOfCorpus);
        using var client = factory.CreateClient();

        using var request = CreateRequest("How to bake a cake?", ConversationId);
        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.IsRefusal.Should().BeTrue();
        body.RefusalReason.Should().Contain("outside what this corpus covers");
        body.Citations.Should().BeEmpty();

        var searches = factory.Sender.ReceivedCalls()
            .Select(call => call.GetArguments().FirstOrDefault())
            .OfType<SearchDocumentsQuery>()
            .Select(query => query.QueryText)
            .ToArray();
        searches.Should().Equal("How to bake a cake?");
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
    public async Task Ask_WithSupervisorRole_IsAllowedToAsk()
    {
        // The supervisor asks the manuals like the crew does; adding to the corpus is his, but so
        // is the question.
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("uncovered question", role: "Supervisor");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var body = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        body.RootElement.GetProperty("isRefusal").GetBoolean().Should().BeTrue();
    }

    [Fact]
    public async Task Ask_WithManagerRole_ReturnsForbidden()
    {
        // The manager runs accounts, allowance and the machine registry, and none of the tools.
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("How do I inspect the pump?", role: "Manager");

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
    public async Task Ask_ReturnsASummaryAboveTheQuoteAndLeavesTheQuoteAlone()
    {
        const string question = "How do I service the hydraulic pump?";
        using var factory = new ChatAskWebApplicationFactory
        {
            SummaryText = "Inspect the pump for vibration and service it as the procedure says."
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest(question);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.Summary.Should().Be("Inspect the pump for vibration and service it as the procedure says.");
        body.Answer.Should().Be("Based on the retrieved passages, inspect the pump for vibration.");
        body.Citations.Should().ContainSingle().Which.DocumentTitle.Should().Be("Pump Maintenance Manual");
        body.IsRefusal.Should().BeFalse();
    }

    [Fact]
    public async Task Ask_WhenTheSummaryInventsAFigure_ThrowsTheSummaryAwayAndKeepsTheAnswer()
    {
        const string question = "How do I service the hydraulic pump?";
        using var factory = new ChatAskWebApplicationFactory
        {
            // The passage says nothing about a figure, so this number cannot have come from it.
            SummaryText = "Tighten the casing bolts to 45.0 Nm and inspect the pump."
        };
        using var client = factory.CreateClient();
        using var request = CreateRequest(question);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.Summary.Should().BeNull();
        body.Answer.Should().Be("Based on the retrieved passages, inspect the pump for vibration.");
    }

    [Fact]
    public async Task Ask_WhenTheQuestionIsRefused_ReturnsNoSummaryAndCallsNoSummariser()
    {
        using var factory = new ChatAskWebApplicationFactory();
        using var client = factory.CreateClient();
        using var request = CreateRequest("uncovered question");

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.IsRefusal.Should().BeTrue();
        body.Summary.Should().BeNull();
        await factory.ModelProvider.DidNotReceive().CompleteAsync(
            Arg.Is<CompletionRequest>(completion => completion.SystemPrompt.Contains("You summarise")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Ask_WhenTheBudgetRefusesTheSummary_StillReturnsTheQuotedAnswer()
    {
        const string question = "How do I service the hydraulic pump?";
        using var factory = new ChatAskWebApplicationFactory { BlockSummaryReservation = true };
        using var client = factory.CreateClient();
        using var request = CreateRequest(question);

        using var response = await client.SendAsync(request);

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        var body = await response.Content.ReadFromJsonAsync<AskResponse>();
        body!.Summary.Should().BeNull();
        body.Answer.Should().Be("Based on the retrieved passages, inspect the pump for vibration.");
        body.Citations.Should().NotBeEmpty();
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
        IReadOnlyList<AskCitation> Citations,
        bool IsRefusal,
        string? RefusalReason,
        string? Summary);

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

    public string? CompletionText { get; set; }

    /// <summary>
    /// Makes the first completion come back cut by the token limit, the way a long procedure answer
    /// did at a 512-token budget.
    /// </summary>
    public bool TruncateFirstCompletion { get; set; }

    /// <summary>
    /// What the summary call returns. The answer call and the summary call are told apart by the
    /// system prompt, which is the only thing that differs between them.
    /// </summary>
    public string? SummaryText { get; set; }

    /// <summary>
    /// Refuses the reservation the summary asks for, after letting the answer's through.
    /// </summary>
    public bool BlockSummaryReservation { get; set; }

    private int completionCalls;

    private int reservations;

    public IReadOnlyList<SearchResult>? SearchResults { get; set; }

    /// <summary>
    /// Answers a search directly when set, so a test can make one question out-of-corpus and the
    /// concatenation of it with the previous question in-corpus.
    /// </summary>
    public Func<SearchDocumentsQuery, SearchDocumentsQueryResult>? SearchHandler { get; set; }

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

                if (SearchHandler is not null)
                {
                    return SearchHandler(call.Arg<SearchDocumentsQuery>());
                }

                return call.Arg<SearchDocumentsQuery>().QueryText is "uncovered question" or "and what about the seal?"
                    ? SearchDocumentsQueryResult.Refused("No sufficiently relevant documents found.")
                    : SearchDocumentsQueryResult.Success(SearchResults ??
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

                if (call.Arg<CompletionRequest>().SystemPrompt.Contains("You summarise", StringComparison.Ordinal))
                {
                    return new CompletionResult(
                        SummaryText ?? "Inspect the pump for vibration.",
                        new TokenUsage(15, 12),
                        ModelIdentifier: "gpt-4o-mini");
                }

                if (TruncateFirstCompletion && Interlocked.Increment(ref completionCalls) == 1)
                {
                    return new CompletionResult(
                        "To replace the mechanical seal on P-101, follow these procedures: 1. Preparation and Required Tools",
                        new TokenUsage(20, 512),
                        FinishReason: "length");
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
                    CompletionText
                    ?? (call.Arg<CompletionRequest>().Prompt.Contains("and what about the seal?", StringComparison.Ordinal)
                        ? "For the pump's seal, inspect it for wear.\nSources: 1"
                        : "Based on the retrieved passages, inspect the pump for vibration.\nSources: 1"),
                    new TokenUsage(20, 10));
            });
        costGovernor.EstimateAndReserveAsync(
                Arg.Any<string>(),
                Arg.Any<int>(),
                Arg.Any<string>(),
                Arg.Any<CancellationToken>(),
                Arg.Any<string?>())
            .Returns(_ =>
            {
                // The answer asks first, the summary second. A blocked summary must not take the
                // answer away, which is what BlockSummaryReservation is for.
                if (BlockSummaryReservation && Interlocked.Increment(ref reservations) > 1)
                {
                    return CostGovernorResult.Blocked(0.001m, 0m);
                }

                return CostGovernorResult.Reserved(Guid.NewGuid(), "gpt-4o-mini", 0.001m, 1m);
            });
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
