namespace EquipFlow.Application.WorkOrders.Commands;

using MediatR;

/// <summary>
/// Cancels a work order that is still in play: one awaiting a decision, or one approved but not yet
/// dispatched. The transition rule lives on the aggregate; this command carries the actor and the
/// reason that go into the audit trail.
/// </summary>
public record CancelWorkOrderCommand(
    Guid WorkOrderId,
    string CancelledBy,
    string? Comment = null,
    string? CorrelationId = null) : IRequest;
