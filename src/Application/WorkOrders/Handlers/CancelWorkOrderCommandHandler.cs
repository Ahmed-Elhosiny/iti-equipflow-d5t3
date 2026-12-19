using EquipFlow.Application.Common;
using EquipFlow.Application.WorkOrders.Commands;
using EquipFlow.Application.WorkOrders.Ports;
using MediatR;

namespace EquipFlow.Application.WorkOrders.Handlers;

public class CancelWorkOrderCommandHandler : IRequestHandler<CancelWorkOrderCommand>
{
    private readonly IWorkOrderRepository _repository;

    public CancelWorkOrderCommandHandler(IWorkOrderRepository repository)
    {
        _repository = repository;
    }

    public async Task Handle(CancelWorkOrderCommand command, CancellationToken cancellationToken = default)
    {
        if (string.IsNullOrWhiteSpace(command.CancelledBy))
            throw new ArgumentException("CancelledBy cannot be empty.", nameof(command.CancelledBy));

        var workOrder = await _repository.GetByIdNoTrackingAsync(command.WorkOrderId, cancellationToken)
            ?? throw new WorkOrderNotFoundException(command.WorkOrderId);

        workOrder.Cancel(command.CancelledBy, command.Comment);

        await _repository.SaveStateTransitionAsync(workOrder, cancellationToken);
    }
}
