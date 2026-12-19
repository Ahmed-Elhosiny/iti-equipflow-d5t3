using EquipFlow.Application.Common;
using EquipFlow.Application.Tests.Fakes;
using EquipFlow.Application.WorkOrders.Commands;
using EquipFlow.Application.WorkOrders.Handlers;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Tests.Handlers;

public class CancelWorkOrderCommandHandlerTests
{
    private const string Technician = "technician-1";
    private const string Supervisor = "supervisor-1";

    private static WorkOrder CreateSubmittedWorkOrder()
    {
        var workOrder = new WorkOrder("Seal replacement", "Seal leaking", "Pump-101", Technician);
        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out the pump", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, Technician);
        workOrder.SubmitForApproval(Technician);
        return workOrder;
    }

    private static async Task<(FakeWorkOrderRepository Repository, Guid WorkOrderId)> SeedAsync(WorkOrder workOrder)
    {
        var repository = new FakeWorkOrderRepository();
        await repository.AddAsync(workOrder);
        return (repository, workOrder.Id);
    }

    [Fact]
    public async Task HandleAsync_ThrowsWorkOrderNotFoundException_WhenWorkOrderDoesNotExist()
    {
        var repository = new FakeWorkOrderRepository();
        var handler = new CancelWorkOrderCommandHandler(repository);

        var act = () => handler.Handle(new CancelWorkOrderCommand(Guid.NewGuid(), Supervisor, "Duplicate"));

        await Assert.ThrowsAsync<WorkOrderNotFoundException>(act);
    }

    [Fact]
    public async Task HandleAsync_ThrowsArgumentException_WhenTheActorIsMissing()
    {
        var (repository, workOrderId) = await SeedAsync(CreateSubmittedWorkOrder());
        var handler = new CancelWorkOrderCommandHandler(repository);

        var act = () => handler.Handle(new CancelWorkOrderCommand(workOrderId, "   ", "Duplicate"));

        await Assert.ThrowsAsync<ArgumentException>(act);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task HandleAsync_CancelsAPendingApprovalWorkOrder_AndSavesIt()
    {
        var (repository, workOrderId) = await SeedAsync(CreateSubmittedWorkOrder());
        var handler = new CancelWorkOrderCommandHandler(repository);

        await handler.Handle(new CancelWorkOrderCommand(workOrderId, Supervisor, "Duplicate of WO-118"));

        var saved = repository.GetSavedWorkOrder(workOrderId);
        Assert.NotNull(saved);
        Assert.Equal(WorkOrderStatus.Cancelled, saved!.Status);
        Assert.Equal(Supervisor, saved.DecisionBy);
        Assert.Equal("Duplicate of WO-118", saved.DecisionComment);
        Assert.Contains(saved.ApprovalActions, a => a.ActionType == ApprovalActionType.Cancelled && a.ActorUserId == Supervisor);
        Assert.True(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task HandleAsync_CancelsAnApprovedWorkOrder()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Approve("supervisor-approver");
        var (repository, workOrderId) = await SeedAsync(workOrder);
        var handler = new CancelWorkOrderCommandHandler(repository);

        await handler.Handle(new CancelWorkOrderCommand(workOrderId, Supervisor, "Repaired under warranty"));

        Assert.Equal(WorkOrderStatus.Cancelled, repository.GetSavedWorkOrder(workOrderId)!.Status);
    }

    [Fact]
    public async Task HandleAsync_Throws_AndSavesNothing_WhenTheWorkOrderIsADraft()
    {
        var workOrder = new WorkOrder("Seal replacement", "Seal leaking", "Pump-101", Technician);
        var (repository, workOrderId) = await SeedAsync(workOrder);
        var handler = new CancelWorkOrderCommandHandler(repository);

        var act = () => handler.Handle(new CancelWorkOrderCommand(workOrderId, Supervisor, "No longer needed"));

        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task HandleAsync_Throws_AndSavesNothing_WhenTheWorkOrderWasDispatched()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Approve("supervisor-approver");
        workOrder.MarkDispatched();
        var (repository, workOrderId) = await SeedAsync(workOrder);
        var handler = new CancelWorkOrderCommandHandler(repository);

        var act = () => handler.Handle(new CancelWorkOrderCommand(workOrderId, Supervisor, "Stop work"));

        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.False(repository.SaveChangesCalled);
    }

    [Fact]
    public async Task HandleAsync_Throws_AndSavesNothing_WhenTheWorkOrderWasRejected()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Reject("supervisor-approver", "Scope too wide");
        var (repository, workOrderId) = await SeedAsync(workOrder);
        var handler = new CancelWorkOrderCommandHandler(repository);

        var act = () => handler.Handle(new CancelWorkOrderCommand(workOrderId, Supervisor, "No longer needed"));

        await Assert.ThrowsAsync<InvalidOperationException>(act);
        Assert.False(repository.SaveChangesCalled);
    }
}
