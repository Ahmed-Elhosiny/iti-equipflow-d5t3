using MediatR;

namespace EquipFlow.Application.Budget.Commands;

/// <summary>
/// Sets a user's budget limit to an absolute amount.
/// </summary>
/// <param name="TargetUserId">The user whose budget is being set.</param>
/// <param name="LimitAmount">The new limit, in dollars.</param>
public sealed record SetUserBudgetCommand(Guid TargetUserId, decimal LimitAmount)
    : IRequest<UserBudgetDto?>;

/// <summary>
/// A user's budget after it was set: the limit and what is left of it.
/// </summary>
/// <param name="UserId">The user.</param>
/// <param name="TotalLimit">The limit now in force.</param>
/// <param name="Consumed">What the user has spent this period.</param>
/// <param name="Reserved">What in-flight reservations are holding.</param>
/// <param name="Available">What is left to spend.</param>
public sealed record UserBudgetDto(
    Guid UserId,
    decimal TotalLimit,
    decimal Consumed,
    decimal Reserved,
    decimal Available);
