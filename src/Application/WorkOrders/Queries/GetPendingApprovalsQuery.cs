using EquipFlow.Application.Ports;
using EquipFlow.Application.WorkOrders.Ports;
using EquipFlow.Domain.Enums;
using MediatR;

namespace EquipFlow.Application.WorkOrders.Queries;

/// <summary>
/// The orders waiting on this caller's decision.
/// </summary>
/// <param name="CallerUserId">The account asking.</param>
/// <param name="CallerRole">The role that account holds.</param>
public sealed record GetPendingApprovalsQuery(string CallerUserId, string CallerRole)
    : IRequest<IEnumerable<WorkOrderDto>>;

/// <summary>
/// Reads the approval queue for one person.
/// </summary>
/// <remarks>
/// The queue is routed, not shared: an order an Engineer raised waits on a Supervisor, everything else
/// waits on an Engineer, and nobody's own order waits on them. The same rule decides the approve and
/// reject actions, so the count in the badge and the buttons on the row cannot disagree.
/// </remarks>
public sealed class GetPendingApprovalsQueryHandler(IWorkOrderRepository repository, IUserRepository users)
    : IRequestHandler<GetPendingApprovalsQuery, IEnumerable<WorkOrderDto>>
{
    public async Task<IEnumerable<WorkOrderDto>> Handle(
        GetPendingApprovalsQuery request,
        CancellationToken cancellationToken)
    {
        var workOrders = await repository.GetByStatusAsync(
            WorkOrderStatus.PendingApproval,
            cancellationToken);

        var raiserIds = workOrders
            .Select(workOrder => workOrder.CreatedBy)
            .Select(id => Guid.TryParse(id, out var parsed) ? parsed : (Guid?)null)
            .Where(id => id.HasValue)
            .Select(id => id!.Value)
            .Distinct()
            .ToList();

        var raiserRoles = await users.GetRolesAsync(raiserIds, cancellationToken);

        var waiting = workOrders
            .Where(workOrder =>
            {
                var role = Guid.TryParse(workOrder.CreatedBy, out var raiserId)
                    && raiserRoles.TryGetValue(raiserId, out var found)
                    ? found
                    : null;

                return WorkOrderApprovalRouting.CanDecide(
                    workOrder.CreatedBy,
                    role,
                    request.CallerUserId,
                    request.CallerRole);
            })
            .ToList();

        var names = await CreatorNames.ResolveAsync(users, waiting, cancellationToken);

        return waiting.Select(workOrder =>
            WorkOrderDto.FromDomain(workOrder, CreatorNames.NameOf(names, workOrder.CreatedBy), CreatorNames.RoleOf(names, workOrder.CreatedBy), id => CreatorNames.NameOf(names, id)));
    }
}
