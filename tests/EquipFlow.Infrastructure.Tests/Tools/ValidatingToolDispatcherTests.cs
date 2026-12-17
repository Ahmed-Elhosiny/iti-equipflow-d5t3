using EquipFlow.Application.Tools.Ports;
using EquipFlow.Infrastructure.Tools.Dispatcher;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace EquipFlow.Infrastructure.Tests.Tools;

public sealed class ValidatingToolDispatcherTests
{
    [Fact]
    public async Task DispatchAsync_NamesTheFailingPathAndTheArgumentsItReceived()
    {
        // What a model actually sends when it follows the work order output contract instead of the
        // tool schema: no equipmentId, no safetyPrerequisites.
        const string modelArguments =
            "{\"title\":\"Inspect overheating pump P-101\",\"description\":\"Inspect bearings and coupling.\",\"requiredParts\":[],\"priority\":\"High\",\"estimatedCost\":125.00}";

        var dispatcher = CreateDispatcher();

        var result = await dispatcher.DispatchAsync(new ToolInvocationRequest(
            "DraftWorkOrder",
            modelArguments,
            new ToolInvocationContext(
                Guid.NewGuid(),
                "Engineer",
                Guid.NewGuid(),
                Guid.NewGuid(),
                "WorkOrderGenerator",
                Guid.NewGuid().ToString())));

        Assert.False(result.Succeeded);
        Assert.Equal(ToolDispatchStatus.BlockedByValidation, result.Status);
        Assert.Contains("equipmentId", result.ErrorMessage);
        Assert.Contains("safetyPrerequisites", result.ErrorMessage);
        Assert.Contains("Received:", result.ErrorMessage);
        Assert.Contains("Inspect overheating pump P-101", result.ErrorMessage);
    }

    [Fact]
    public async Task DispatchAsync_LetsValidArgumentsThrough()
    {
        const string modelArguments =
            "{\"equipmentId\":\"P-101\",\"title\":\"Inspect pump\",\"description\":\"Inspect bearings.\",\"estimatedCost\":125.00,\"requiredParts\":[],\"safetyPrerequisites\":[\"Lock out the pump\"]}";

        var inner = Substitute.For<IToolDispatcher>();
        inner.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "DraftWorkOrder", true, ToolDispatchStatus.Success, "{\"Success\":true}", null, null)));
        var dispatcher = new ValidatingToolDispatcher(inner, NullLogger<ValidatingToolDispatcher>.Instance);

        var result = await dispatcher.DispatchAsync(new ToolInvocationRequest(
            "DraftWorkOrder",
            modelArguments,
            new ToolInvocationContext(
                Guid.NewGuid(),
                "Engineer",
                Guid.NewGuid(),
                Guid.NewGuid(),
                "WorkOrderGenerator",
                Guid.NewGuid().ToString())));

        Assert.True(result.Succeeded);
        await inner.Received(1).DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>());
    }

    private static ValidatingToolDispatcher CreateDispatcher()
    {
        var inner = Substitute.For<IToolDispatcher>();
        inner.DispatchAsync(Arg.Any<ToolInvocationRequest>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(new ToolDispatchResult(
                "DraftWorkOrder", true, ToolDispatchStatus.Success, "{}", null, null)));
        return new ValidatingToolDispatcher(inner, NullLogger<ValidatingToolDispatcher>.Instance);
    }
}
