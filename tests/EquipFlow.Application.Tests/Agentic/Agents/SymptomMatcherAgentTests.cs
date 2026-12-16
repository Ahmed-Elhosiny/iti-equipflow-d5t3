using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Agents;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Options;
using EquipFlow.Application.Tools.Ports;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace EquipFlow.Application.Tests.Agentic.Agents;

public sealed class SymptomMatcherAgentTests
{
    [Fact]
    public async Task ExecuteAsync_AfterRetrievingEvidence_DisablesToolsAndIncludesEvidenceInPrompt()
    {
        var requests = new List<CompletionRequest>();
        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var request = callInfo.Arg<CompletionRequest>();
                requests.Add(request);

                return Task.FromResult(requests.Count == 1
                    ? new CompletionResult(
                        string.Empty,
                        new TokenUsage(1, 1),
                        ToolCalls:
                        [
                            new ToolCall("search", "SearchManuals", "{\"query\":\"bearing housing hot\"}")
                        ])
                    : new CompletionResult(
                        "{\"EquipmentId\":\"P-101\",\"ManualRevision\":\"rev-1\",\"MatchedSymptoms\":[\"bearing housing is hot\"],\"Reasoning\":\"The retrieved guide covers the reported symptom.\"}",
                        new TokenUsage(1, 1)));
            });

        var toolDispatcher = Substitute.For<IToolDispatcher>();
        toolDispatcher.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "SearchManuals",
                true,
                ToolDispatchStatus.Success,
                "{\"Chunks\":[{\"ChunkId\":\"10101010-1010-1010-1010-101010101010\",\"Content\":\"P-101 bearing housing troubleshooting guide\",\"Score\":0.95,\"Citation\":{\"DocumentId\":\"20202020-2020-2020-2020-202020202020\",\"DocumentTitle\":\"P-101 troubleshooting guide\",\"Page\":12,\"Section\":\"Bearing housing\"}}]}",
                null,
                null)));

        var agent = new SymptomMatcherAgent(
            llmProvider,
            toolDispatcher,
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 2, MaxRetries = 0 }));
        var context = new TestAgentContext();

        var result = await agent.ExecuteAsync(
            new SymptomMatchInput("bearing housing is running hot after greasing", "P-101"),
            context);

        Assert.True(result.IsGrounded);
        Assert.Equal(2, requests.Count);
        Assert.NotNull(requests[0].Tools);
        Assert.Null(requests[1].Tools);
        Assert.DoesNotContain("No evidence retrieved yet.", requests[1].Prompt);
        Assert.Contains("[Passage 1]", requests[1].Prompt);
        Assert.Contains("P-101 troubleshooting guide", requests[1].Prompt);
    }

    [Fact]
    public async Task ExecuteAsync_RetrievesManualsBeforeTheFirstModelCall_SoGroundingDoesNotDependOnTheModelSearching()
    {
        // The model answers straight away and never asks for a search. Grounding must still come
        // from passages the agent fetched itself.
        var requests = new List<CompletionRequest>();
        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                requests.Add(callInfo.Arg<CompletionRequest>());
                return Task.FromResult(new CompletionResult(
                    "{\"EquipmentId\":\"P-101\",\"ManualRevision\":\"3.2\",\"MatchedSymptoms\":[\"vibration\"],\"Reasoning\":\"The troubleshooting guide covers vibration and low discharge pressure.\"}",
                    new TokenUsage(1, 1)));
            });

        var toolDispatcher = Substitute.For<IToolDispatcher>();
        toolDispatcher.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "SearchManuals",
                true,
                ToolDispatchStatus.Success,
                "{\"Chunks\":[{\"ChunkId\":\"10101010-1010-1010-1010-101010101010\",\"Content\":\"Vibration above 4.5 mm/s rms with falling discharge pressure indicates cavitation.\",\"Score\":0.5,\"Citation\":{\"DocumentId\":\"20202020-2020-2020-2020-202020202020\",\"DocumentTitle\":\"P-101 Centrifugal Pump Troubleshooting Guide\",\"Page\":4,\"Section\":\"Cavitation\"}}]}",
                null,
                null)));

        var agent = new SymptomMatcherAgent(
            llmProvider,
            toolDispatcher,
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 3, MaxRetries = 0 }));

        var result = await agent.ExecuteAsync(
            new SymptomMatchInput(
                "P-101 on Line-1 is vibrating and losing pressure. The vibration reading climbed from 3.1 to 4.8 mm/s rms this week.",
                "P-101"),
            new TestAgentContext());

        Assert.True(result.Output.IsGrounded);
        Assert.Single(requests);
        Assert.Contains("P-101 Centrifugal Pump Troubleshooting Guide", requests[0].Prompt);
        Assert.Contains("indicates cavitation", requests[0].Prompt);
        // Two searches, pinned separately: the question as asked (no equipment filter, which is the
        // search the rest of the app runs, so a cited passage can be opened from the same question)
        // and the machine the user picked. The old assertion could not tell them apart.
        await toolDispatcher.Received(1).DispatchAsync(
            Arg.Is<ToolInvocationRequest>(request =>
                request.ToolName == "SearchManuals"
                && request.ArgumentsJson.Contains("vibrating")
                && request.ArgumentsJson.Contains("\"equipmentId\":null")),
            Arg.Any<CancellationToken>());
        await toolDispatcher.Received(1).DispatchAsync(
            Arg.Is<ToolInvocationRequest>(request =>
                request.ToolName == "SearchManuals"
                && request.ArgumentsJson.Contains("vibrating")
                && request.ArgumentsJson.Contains("\"equipmentId\":\"P-101\"")),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ExecuteAsync_WhenNoPassagesAreRetrievedAndTheModelDoesNotSearch_IsNotGrounded()
    {
        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new CompletionResult(
                "{\"EquipmentId\":\"K-501\",\"ManualRevision\":\"unknown\",\"MatchedSymptoms\":[\"vibration\"],\"Reasoning\":\"No passages.\"}",
                new TokenUsage(1, 1))));

        var toolDispatcher = Substitute.For<IToolDispatcher>();
        toolDispatcher.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "SearchManuals",
                true,
                ToolDispatchStatus.Success,
                "{\"Chunks\":[]}",
                null,
                null)));

        var agent = new SymptomMatcherAgent(
            llmProvider,
            toolDispatcher,
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 3, MaxRetries = 0 }));

        var result = await agent.ExecuteAsync(
            new SymptomMatchInput("pump vibrating", "K-501"),
            new TestAgentContext());

        Assert.False(result.Output.IsGrounded);
    }

    [Fact]
    public async Task ExecuteAsync_AfterAFaultHistoryCallWithNoPassages_AsksForAManualSearchInsteadOfClosingTheLoop()
    {
        var requests = new List<CompletionRequest>();
        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                requests.Add(callInfo.Arg<CompletionRequest>());
                return Task.FromResult(requests.Count == 1
                    ? new CompletionResult(
                        string.Empty,
                        new TokenUsage(1, 1),
                        ToolCalls: [new ToolCall("history", "QueryFaultHistory", "{\"equipmentId\":\"P-101\"}")])
                    : new CompletionResult(
                        "{\"EquipmentId\":\"P-101\",\"ManualRevision\":\"3.2\",\"MatchedSymptoms\":[\"vibration\"],\"Reasoning\":\"Fault history only.\"}",
                        new TokenUsage(1, 1)));
            });

        var toolDispatcher = Substitute.For<IToolDispatcher>();
        toolDispatcher.DispatchAsync(
                Arg.Is<ToolInvocationRequest>(request => request.ToolName == "SearchManuals"),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "SearchManuals", true, ToolDispatchStatus.Success, "{\"Chunks\":[]}", null, null)));
        toolDispatcher.DispatchAsync(
                Arg.Is<ToolInvocationRequest>(request => request.ToolName == "QueryFaultHistory"),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "QueryFaultHistory",
                true,
                ToolDispatchStatus.Success,
                "{\"Records\":[{\"FaultDescription\":\"seal leak\"}]}",
                null,
                null)));

        var agent = new SymptomMatcherAgent(
            llmProvider,
            toolDispatcher,
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 3, MaxRetries = 0 }));

        var result = await agent.ExecuteAsync(
            new SymptomMatchInput("P-101 vibrating", "P-101"),
            new TestAgentContext());

        Assert.Equal(2, requests.Count);
        Assert.Contains("Call SearchManuals", requests[1].SystemPrompt);
        Assert.DoesNotContain("Do not call any more tools", requests[1].SystemPrompt);
        Assert.False(result.Output.IsGrounded);
    }

    private sealed record TestAgentContext : IAgentContext
    {
        public string CorrelationId => "30303030-3030-3030-3030-303030303030";
        public string UserId => "40404040-4040-4040-4040-404040404040";
        public string UserRole => "Engineer";
        public string? ReservationId => null;
    }
}
