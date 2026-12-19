using MediatR;

namespace EquipFlow.Application.Budget.Queries;

public sealed record GetPendingBudgetRequestsQuery : IRequest<IReadOnlyList<PendingBudgetRequestDto>>;

/// <summary>
/// A pending budget increase request as a reviewer sees it.
/// </summary>
/// <param name="Id">Identifier of the request.</param>
/// <param name="UserId">Identifier of the user who asked for the increase.</param>
/// <param name="Username">
/// The requester's username, resolved here because the screen has nothing human to print from an
/// identifier and printed "user 000000" instead.
/// </param>
/// <param name="RequestedAmount">The amount the requester asked for.</param>
/// <param name="Reason">The reason the requester gave.</param>
/// <param name="CreatedAt">When the request was made.</param>
public sealed record PendingBudgetRequestDto(
    Guid Id,
    Guid UserId,
    string Username,
    decimal RequestedAmount,
    string Reason,
    DateTimeOffset CreatedAt);
