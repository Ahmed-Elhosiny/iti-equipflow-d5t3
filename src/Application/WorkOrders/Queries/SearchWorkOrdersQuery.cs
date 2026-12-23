using EquipFlow.Application.Common;
using EquipFlow.Application.Ports;
using EquipFlow.Application.WorkOrders.Ports;
using EquipFlow.Domain.Enums;
using MediatR;

namespace EquipFlow.Application.WorkOrders.Queries;

/// <summary>
/// A fleet-wide work order search for the roles that already carry fleet-wide visibility
/// (Manager and Supervisor). The caller's role is enforced at the endpoint; this query owns the
/// filters, the paging bounds and the user-id resolution.
/// </summary>
public sealed record SearchWorkOrdersQuery(
    string RequestingUserId,
    WorkOrderStatus? Status = null,
    string? Equipment = null,
    string? CreatedBy = null,
    DateTimeOffset? CreatedFrom = null,
    DateTimeOffset? CreatedToExclusive = null,
    string? DecidedBy = null,
    int Page = 1,
    int PageSize = WorkOrderSearchLimits.DefaultPageSize) : IRequest<PagedResult<WorkOrderDto>>;

public static class WorkOrderSearchLimits
{
    public const int DefaultPageSize = 20;
    public const int MaxPageSize = 100;
}

public sealed class SearchWorkOrdersQueryHandler(IWorkOrderRepository repository, IUserRepository users)
    : IRequestHandler<SearchWorkOrdersQuery, PagedResult<WorkOrderDto>>
{
    public async Task<PagedResult<WorkOrderDto>> Handle(
        SearchWorkOrdersQuery request,
        CancellationToken cancellationToken = default)
    {
        if (request.Page < 1)
        {
            throw new ArgumentException("page must be 1 or greater.", nameof(request.Page));
        }

        if (request.PageSize < 1 || request.PageSize > WorkOrderSearchLimits.MaxPageSize)
        {
            throw new ArgumentException(
                $"pageSize must be between 1 and {WorkOrderSearchLimits.MaxPageSize}.",
                nameof(request.PageSize));
        }

        if (request.CreatedFrom.HasValue
            && request.CreatedToExclusive.HasValue
            && request.CreatedFrom.Value >= request.CreatedToExclusive.Value)
        {
            throw new ArgumentException(
                "createdFrom must be earlier than createdTo.",
                nameof(request.CreatedFrom));
        }

        var criteria = new WorkOrderSearchCriteria(
            request.Status,
            Normalise(request.Equipment),
            ResolveUserFilter(request.CreatedBy, request.RequestingUserId, "createdBy"),
            request.CreatedFrom,
            request.CreatedToExclusive,
            ResolveUserFilter(request.DecidedBy, request.RequestingUserId, "decidedBy"),
            request.RequestingUserId,
            request.Page,
            request.PageSize);

        var (items, totalCount) = await repository.SearchAsync(criteria, cancellationToken);
        var names = await CreatorNames.ResolveAsync(users, items, cancellationToken);

        return new PagedResult<WorkOrderDto>(
            items.Select(workOrder =>
                WorkOrderDto.FromDomain(workOrder, CreatorNames.NameOf(names, workOrder.CreatedBy), CreatorNames.RoleOf(names, workOrder.CreatedBy), id => CreatorNames.NameOf(names, id))).ToList(),
            request.Page,
            request.PageSize,
            totalCount);
    }

    private static string? Normalise(string? value) =>
        string.IsNullOrWhiteSpace(value) ? null : value.Trim();

    /// <summary>
    /// Resolves a user filter to the id the store holds. "me" means the caller; anything else has to
    /// be a user id, because a typo that quietly returns an empty list reads as "no work orders"
    /// rather than as a mistake.
    /// </summary>
    private static string? ResolveUserFilter(string? value, string requestingUserId, string parameterName)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        var trimmed = value.Trim();

        if (string.Equals(trimmed, "me", StringComparison.OrdinalIgnoreCase))
        {
            return requestingUserId;
        }

        if (Guid.TryParse(trimmed, out var userId))
        {
            return userId.ToString();
        }

        throw new ArgumentException($"{parameterName} must be a user id or 'me'.", parameterName);
    }
}
