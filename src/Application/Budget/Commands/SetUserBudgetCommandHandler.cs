using EquipFlow.Application.Budget.Ports;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using MediatR;

namespace EquipFlow.Application.Budget.Commands;

/// <summary>
/// Sets a user's budget limit, creating the budget when the user has none yet.
/// </summary>
/// <remarks>
/// The limit can go up or down, including below what the user has already spent. Lowering it below
/// the spend is how the refusal is demonstrated deliberately, and it is safe: the spend already
/// happened, the available amount becomes zero, and nothing new is reserved until the limit is
/// raised or the period resets.
/// </remarks>
public sealed class SetUserBudgetCommandHandler(IUserBudgetRepository repository)
    : IRequestHandler<SetUserBudgetCommand, UserBudgetDto?>
{
    /// <summary>The largest limit a single call may set, to catch a mistyped amount.</summary>
    public const decimal MaximumLimit = 1_000_000m;

    public async Task<UserBudgetDto?> Handle(
        SetUserBudgetCommand request,
        CancellationToken cancellationToken)
    {
        if (request.TargetUserId == Guid.Empty)
        {
            throw new ArgumentException("A user is required.", nameof(request));
        }

        if (request.LimitAmount < 0)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                "The limit cannot be negative.");
        }

        if (request.LimitAmount > MaximumLimit)
        {
            throw new ArgumentOutOfRangeException(
                nameof(request),
                $"The limit cannot exceed {MaximumLimit:0}.");
        }

        var limit = Money.FromDecimal(request.LimitAmount);
        var budget = await repository.GetByUserIdForUpdateAsync(request.TargetUserId, cancellationToken);

        if (budget is null)
        {
            budget = new UserBudget(request.TargetUserId, limit);
            await repository.AddAsync(budget, cancellationToken);
        }
        else
        {
            budget.SetLimit(limit);
        }

        await repository.UpdateAsync(budget, cancellationToken);

        return new UserBudgetDto(
            budget.UserId,
            budget.TotalLimit.Amount,
            budget.ConsumedAmount.Amount,
            budget.ReservedAmount.Amount,
            budget.AvailableAmount.Amount);
    }
}
