using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Agents;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Options;
using EquipFlow.Application.Tools.Ports;
using NSubstitute;

namespace EquipFlow.Application.Tests.Agentic.Agents;

public sealed class DiagnosticSafetyPlannerAgentTests
{
    [Fact]
    public async Task ExecuteAsync_GivesTheModelThePassagesAndTheirIdentifiers()
    {
        var requests = new List<CompletionRequest>();
        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                requests.Add(callInfo.Arg<CompletionRequest>());
                return Task.FromResult(new CompletionResult(
                    "{\"Steps\":[{\"Description\":\"Check the 4.5 mm/s rms alarm\",\"EvidenceChunkId\":\"11111111-1111-1111-1111-111111111111\"}],\"SafetyPrerequisites\":[{\"Description\":\"Isolate the pump\",\"IsMandatory\":true}],\"Reasoning\":\"Vibration.\"}",
                    new TokenUsage(1, 1)));
            });

        var chunkId = Guid.Parse("11111111-1111-1111-1111-111111111111");
        var evidence = new List<EvidenceChunk>
        {
            new(chunkId, "Vibration alarm is 4.5 mm/s rms.", 0.5, Guid.NewGuid(),
                "P-101 Centrifugal Pump Operation and Maintenance Manual", 6, "Condition Monitoring")
        };

        var agent = new DiagnosticSafetyPlannerAgent(
            llmProvider,
            Substitute.For<IToolDispatcher>(),
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 2, MaxRetries = 0 }));

        var result = await agent.ExecuteAsync(
            new DiagnosticPlanInput("P-101", "3.2", ["vibration and low discharge pressure"], evidence),
            new TestAgentContext());

        Assert.Null(result.Error);
        Assert.Single(requests);
        Assert.Contains($"[Passage 1] id={chunkId}", requests[0].Prompt);
        Assert.Contains("P-101 Centrifugal Pump Operation and Maintenance Manual", requests[0].Prompt);
        Assert.Contains("Vibration alarm is 4.5 mm/s rms.", requests[0].Prompt);
        Assert.Contains("copy the id exactly", requests[0].SystemPrompt, StringComparison.OrdinalIgnoreCase);
        Assert.Equal(chunkId.ToString(), Assert.Single(result.Output.Steps).EvidenceChunkId);
    }

    private sealed record TestAgentContext : IAgentContext
    {
        public string CorrelationId => "30303030-3030-3030-3030-303030303030";
        public string UserId => "40404040-4040-4040-4040-404040404040";
        public string UserRole => "Engineer";
        public string? ReservationId => null;
    }
}
