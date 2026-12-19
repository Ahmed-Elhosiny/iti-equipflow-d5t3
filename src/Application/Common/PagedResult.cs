namespace EquipFlow.Application.Common;

/// <summary>
/// One page of a larger result set, carrying the numbers a client needs to page through the rest
/// without a second call: the requested page, the page size it was given, and the total count.
/// </summary>
public sealed record PagedResult<T>(
    IReadOnlyList<T> Items,
    int Page,
    int PageSize,
    int TotalCount)
{
    /// <summary>
    /// The number of pages the full result set spans. Zero when nothing matched, so a client can
    /// tell "no results" from "the last page".
    /// </summary>
    public int TotalPages => TotalCount <= 0 ? 0 : (TotalCount + PageSize - 1) / PageSize;
}
