using System.Text.Json.Nodes;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Agentic.Agents;
using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Options;
using EquipFlow.Application.Tools.Ports;
using NSubstitute;

namespace EquipFlow.Application.Tests.Agentic.Agents;

public sealed class WorkOrderGeneratorAgentTests
{
    [Fact]
    public async Task ExecuteAsync_FillsTheDraftArgumentsTheModelCannotKnow()
    {
        // What a model sends when it follows the prompt's work order contract rather than the tool
        // schema: the documented names, no equipment id, no safety prerequisites.
        const string modelDraftArguments =
            "{\"Title\":\"Inspect overheating pump P-101\",\"Description\":\"Inspect bearings and coupling.\",\"RequiredParts\":[\"Bearing 6309\"],\"Priority\":\"High\",\"EstimatedCost\":\"125.00\"}";

        var completions = new Queue<CompletionResult>(new[]
        {
            new CompletionResult(
                string.Empty,
                new TokenUsage(1, 1),
                ToolCalls: [new ToolCall("budget", "ValidateBudget", "{\"estimatedTokens\":3000}")]),
            new CompletionResult(
                string.Empty,
                new TokenUsage(1, 1),
                ToolCalls: [new ToolCall("draft", "DraftWorkOrder", modelDraftArguments)]),
            new CompletionResult(
                "{\"Title\":\"Inspect overheating pump P-101\",\"Description\":\"Inspect bearings.\",\"RequiredParts\":[\"Bearing 6309\"],\"Priority\":\"High\",\"WorkOrderId\":null,\"Summary\":\"Draft\",\"EstimatedCost\":125.00}",
                new TokenUsage(1, 1))
        });

        var llmProvider = Substitute.For<ILLMProvider>();
        llmProvider.CompleteAsync(Arg.Any<CompletionRequest>(), Arg.Any<CancellationToken>())
            .Returns(_ => Task.FromResult(completions.Dequeue()));

        var dispatched = new List<ToolInvocationRequest>();
        var toolDispatcher = Substitute.For<IToolDispatcher>();
        toolDispatcher.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(callInfo =>
            {
                var request = callInfo.Arg<ToolInvocationRequest>();
                dispatched.Add(request);
                var result = request.ToolName == "ValidateBudget"
                    ? "{\"IsApproved\":true,\"RemainingBudget\":9.50,\"RejectionReason\":null}"
                    : "{\"Success\":true,\"Status\":\"Drafted\",\"WorkOrderId\":null}";
                return Task.FromResult(new ToolDispatchResult(
                    request.ToolName, true, ToolDispatchStatus.Success, result, null, null));
            });

        var plan = new DiagnosticPlanOutput(
            [new DiagnosticStep("Inspect pump bearings and coupling", null)],
            [
                new SafetyPrerequisite("Isolate and lock out the pump", true),
                new SafetyPrerequisite("Verify zero energy before work", true)
            ],
            "Vibration with falling discharge pressure.");

        var agent = new WorkOrderGeneratorAgent(
            llmProvider,
            toolDispatcher,
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MaxIterations = 4, MaxRetries = 0 }));

        var result = await agent.ExecuteAsync(
            new WorkOrderInput("P-101", plan),
            new TestAgentContext());

        Assert.Null(result.Error);
        var draft = Assert.Single(dispatched, request => request.ToolName == "DraftWorkOrder");
        var arguments = JsonNode.Parse(draft.ArgumentsJson)!.AsObject();

        Assert.Equal("P-101", arguments["equipmentId"]!.GetValue<string>());
        Assert.Equal("Inspect overheating pump P-101", arguments["title"]!.GetValue<string>());
        Assert.Equal("Inspect bearings and coupling.", arguments["description"]!.GetValue<string>());
        Assert.Equal("Bearing 6309", Assert.Single(arguments["requiredParts"]!.AsArray())!.GetValue<string>());
        Assert.Equal(125.00m, arguments["estimatedCost"]!.GetValue<decimal>());
        Assert.Equal(
            ["Isolate and lock out the pump", "Verify zero energy before work"],
            arguments["safetyPrerequisites"]!.AsArray().Select(node => node!.GetValue<string>()));
        // The names the schema does not declare are not forwarded.
        Assert.Null(arguments["Priority"]);
    }

    private sealed record TestAgentContext : IAgentContext
    {
        public string CorrelationId => "30303030-3030-3030-3030-303030303030";
        public string UserId => "40404040-4040-4040-4040-404040404040";
        public string UserRole => "Engineer";
        public string? ReservationId => null;
    }
}
