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
        Assert.Contains("Tool 'SearchManuals' result:", requests[1].Prompt);
        Assert.Contains("P-101 troubleshooting guide", requests[1].Prompt);
    }

    private sealed record TestAgentContext : IAgentContext
    {
        public string CorrelationId => "30303030-3030-3030-3030-303030303030";
        public string UserId => "40404040-4040-4040-4040-404040404040";
        public string UserRole => "Engineer";
        public string? ReservationId => null;
    }
}
