using MediatR;

namespace EquipFlow.Application.Budget.Queries;

public sealed record GetMyBudgetIncreaseRequestsQuery(Guid UserId)
    : IRequest<IReadOnlyList<MyBudgetIncreaseRequestDto>>;

public sealed record MyBudgetIncreaseRequestDto(
    Guid Id,
    decimal RequestedAmount,
    string Reason,
    string Status,
    DateTimeOffset CreatedAt,
    DateTimeOffset? ReviewedAt);
