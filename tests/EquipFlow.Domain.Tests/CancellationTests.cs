using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using Xunit;

namespace EquipFlow.Domain.Tests;

/// <summary>
/// The cancellation rule: a work order that is still in play can be cancelled, one that is not
/// cannot, and every cancellation lands in the audit trail with its actor and reason.
/// </summary>
public class CancellationTests
{
    private const string Technician = "technician-1";
    private const string Approver = "supervisor-approver";
    private const string Canceller = "supervisor-canceller";

    private static WorkOrder CreateSubmittedWorkOrder()
    {
        var workOrder = new WorkOrder(
            title: "Mechanical seal replacement",
            symptom: "Seal is leaking at the pump housing",
            equipmentName: "Pump-101",
            createdBy: Technician);

        var prerequisite = workOrder.AddSafetyPrerequisite("Lock out and tag out the pump", isMandatory: true, sortOrder: 1);
        workOrder.CompleteSafetyPrerequisite(prerequisite.Id, Technician);
        workOrder.SubmitForApproval(Technician);

        return workOrder;
    }

    private static WorkOrder CreateApprovedWorkOrder()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Approve(Approver, "Scope looks right");
        return workOrder;
    }

    [Fact]
    public void Cancel_TransitionsPendingApprovalToCancelled()
    {
        var workOrder = CreateSubmittedWorkOrder();

        workOrder.Cancel(Canceller, "Duplicate of WO-118");

        Assert.Equal(WorkOrderStatus.Cancelled, workOrder.Status);
        Assert.Equal(Canceller, workOrder.DecisionBy);
        Assert.Equal("Duplicate of WO-118", workOrder.DecisionComment);
        Assert.NotNull(workOrder.DecisionAtUtc);
    }

    [Fact]
    public void Cancel_RecordsACancelledActionWithActorAndReason()
    {
        var workOrder = CreateSubmittedWorkOrder();

        workOrder.Cancel(Canceller, "Duplicate of WO-118");

        var action = Assert.Single(workOrder.ApprovalActions, a => a.ActionType == ApprovalActionType.Cancelled);
        Assert.Equal(Canceller, action.ActorUserId);
        Assert.Equal("Duplicate of WO-118", action.Comment);
        Assert.Equal(workOrder.Id, action.WorkOrderId);
    }

    [Fact]
    public void Cancel_TransitionsApprovedToCancelled()
    {
        var workOrder = CreateApprovedWorkOrder();

        workOrder.Cancel(Canceller, "Equipment repaired by the OEM under warranty");

        Assert.Equal(WorkOrderStatus.Cancelled, workOrder.Status);
        Assert.Equal(Canceller, workOrder.DecisionBy);
    }

    [Fact]
    public void Cancel_KeepsTheEarlierApprovalInTheAuditTrail()
    {
        var workOrder = CreateApprovedWorkOrder();

        workOrder.Cancel(Canceller, "Cancelled before dispatch");

        Assert.Collection(
            workOrder.ApprovalActions,
            action =>
            {
                Assert.Equal(ApprovalActionType.Submitted, action.ActionType);
                Assert.Equal(Technician, action.ActorUserId);
            },
            action =>
            {
                Assert.Equal(ApprovalActionType.Approved, action.ActionType);
                Assert.Equal(Approver, action.ActorUserId);
            },
            action =>
            {
                Assert.Equal(ApprovalActionType.Cancelled, action.ActionType);
                Assert.Equal(Canceller, action.ActorUserId);
            });

        // The latest decision is the cancellation; who approved is still readable from the trail.
        Assert.Equal(Canceller, workOrder.DecisionBy);
    }

    [Fact]
    public void Cancel_Throws_WhenWorkOrderIsStillADraft()
    {
        var workOrder = new WorkOrder("Seal replacement", "Seal leaking", "Pump-101", Technician);

        var act = () => workOrder.Cancel(Canceller, "No longer needed");

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal(WorkOrderStatus.Draft, workOrder.Status);
    }

    [Fact]
    public void Cancel_Throws_WhenWorkOrderWasRejected()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Reject(Approver, "Scope too wide");

        var act = () => workOrder.Cancel(Canceller, "No longer needed");

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal(WorkOrderStatus.Rejected, workOrder.Status);
    }

    [Fact]
    public void Cancel_Throws_WhenWorkOrderWasDispatched()
    {
        var workOrder = CreateApprovedWorkOrder();
        workOrder.MarkDispatched();

        var act = () => workOrder.Cancel(Canceller, "No longer needed");

        Assert.Throws<InvalidOperationException>(act);
        Assert.Equal(WorkOrderStatus.Dispatched, workOrder.Status);
    }

    [Fact]
    public void Cancel_Throws_WhenWorkOrderIsAlreadyCancelled()
    {
        var workOrder = CreateSubmittedWorkOrder();
        workOrder.Cancel(Canceller, "Duplicate");

        var act = () => workOrder.Cancel(Canceller, "Duplicate again");

        Assert.Throws<InvalidOperationException>(act);
        Assert.Single(workOrder.ApprovalActions, a => a.ActionType == ApprovalActionType.Cancelled);
    }

    [Fact]
    public void Cancel_Throws_AndLeavesTheOrderIntact_WhenTheActorIsMissing()
    {
        var workOrder = CreateSubmittedWorkOrder();

        var act = () => workOrder.Cancel("   ", "No reason given");

        Assert.Throws<ArgumentException>(act);
        Assert.Equal(WorkOrderStatus.PendingApproval, workOrder.Status);
        Assert.Null(workOrder.DecisionBy);
        Assert.DoesNotContain(workOrder.ApprovalActions, a => a.ActionType == ApprovalActionType.Cancelled);
    }
}
