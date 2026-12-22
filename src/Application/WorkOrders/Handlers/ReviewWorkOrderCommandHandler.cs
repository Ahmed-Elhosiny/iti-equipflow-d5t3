using EquipFlow.Application.Common;
using EquipFlow.Application.WorkOrders.Commands;
using EquipFlow.Application.Ports;
using EquipFlow.Application.WorkOrders.Ports;
using MediatR;

namespace EquipFlow.Application.WorkOrders.Handlers;

public class ReviewWorkOrderCommandHandler : IRequestHandler<ReviewWorkOrderCommand>
{
    private readonly IWorkOrderRepository _repository;

    private readonly IUserRepository _users;

    public ReviewWorkOrderCommandHandler(IWorkOrderRepository repository, IUserRepository users)
    {
        _repository = repository;
        _users = users;
    }

    public async Task Handle(ReviewWorkOrderCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.ReviewerUserId))
            throw new ArgumentException("ReviewerUserId cannot be empty.", nameof(command.ReviewerUserId));

        var workOrder = await _repository.GetByIdNoTrackingAsync(command.WorkOrderId, cancellationToken)
            ?? throw new WorkOrderNotFoundException(command.WorkOrderId);

        // Nobody decides their own order, and an order goes to the role its raiser's role routes to.
        // The endpoint allows both approving roles in, so this is where the conditional rule lands.
        var raiserRole = Guid.TryParse(workOrder.CreatedBy, out var raiserId)
            ? (await _users.GetRolesAsync([raiserId], cancellationToken)).GetValueOrDefault(raiserId)
            : null;

        if (!WorkOrderApprovalRouting.CanDecide(
                workOrder.CreatedBy,
                raiserRole,
                command.ReviewerUserId,
                command.ReviewerRole))
        {
            throw new WorkOrderApprovalNotYoursException(
                string.Equals(workOrder.CreatedBy, command.ReviewerUserId, StringComparison.OrdinalIgnoreCase)
                    ? "Nobody decides their own work order."
                    : "This work order is waiting on the other approving role.");
        }

        switch (command.Decision)
        {
            case WorkOrderReviewDecision.Approve:
                workOrder.Approve(command.ReviewerUserId, command.Comment);
                break;
            case WorkOrderReviewDecision.Reject:
                workOrder.Reject(command.ReviewerUserId, command.Comment);
                break;
            case WorkOrderReviewDecision.EditAndApprove:
                workOrder.EditAndApprove(
                    command.ReviewerUserId, 
                    command.Comment,
                    command.Title,
                    command.Symptom,
                    command.EquipmentName,
                    command.EquipmentAssetNumber,
                    command.ManualRevision,
                    command.Location);
                break;
            default:
                throw new ArgumentException($"Unknown decision type: {command.Decision}", nameof(command.Decision));
        }

        await _repository.SaveStateTransitionAsync(workOrder, cancellationToken);
    }
}