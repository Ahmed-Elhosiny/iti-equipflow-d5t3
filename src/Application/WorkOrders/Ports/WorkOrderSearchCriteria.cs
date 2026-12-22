using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.WorkOrders.Ports;

/// <summary>
/// The filters a fleet-wide work order search applies. Every field is already resolved to the value
/// the store compares against: user ids are canonical strings, dates are UTC instants, and an
/// absent value means the filter is not applied.
/// </summary>
/// <param name="Status">Only orders in this status, or null for every status.</param>
/// <param name="Equipment">Case-insensitive fragment matched against the equipment name or asset number.</param>
/// <param name="CreatedByUserId">Only orders raised by this user id.</param>
/// <param name="CreatedFromInclusiveUtc">Only orders created at or after this instant.</param>
/// <param name="CreatedToExclusiveUtc">Only orders created before this instant (an exclusive bound so a whole day can be expressed).</param>
/// <param name="DecidedByUserId">
/// Only orders this user decided: either the latest decision on the order, or any approval action
/// they recorded, so an order they approved stays in their view after someone else cancels it.
/// </param>
/// <param name="DraftsVisibleToUserId">
/// The only account whose drafts the search may return. A draft is work its author has not
/// finished writing, so it is visible to that author alone, whatever the reader's role.
/// </param>
/// <param name="Page">1-based page number.</param>
/// <param name="PageSize">Rows per page.</param>
public sealed record WorkOrderSearchCriteria(
    WorkOrderStatus? Status,
    string? Equipment,
    string? CreatedByUserId,
    DateTimeOffset? CreatedFromInclusiveUtc,
    DateTimeOffset? CreatedToExclusiveUtc,
    string? DecidedByUserId,
    string? DraftsVisibleToUserId,
    int Page,
    int PageSize);
