using EquipFlow.Application.Budget.Commands;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using NSubstitute;

namespace EquipFlow.Application.Tests.Budget;

/// <summary>
/// A manager sets a user's budget, which is how the cost refusal is demonstrated deliberately
/// rather than by luck.
/// </summary>
public sealed class SetUserBudgetCommandHandlerTests
{
    [Fact]
    public async Task Handle_SetsTheLimitOnAnExistingBudget()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(100m));
        var repository = Substitute.For<IUserBudgetRepository>();
        repository.GetByUserIdForUpdateAsync(userId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UserBudget?>(budget));

        var handler = new SetUserBudgetCommandHandler(repository);

        var result = await handler.Handle(new SetUserBudgetCommand(userId, 0.01m), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(0.01m, result!.TotalLimit);
        Assert.Equal(0.01m, result.Available);
        await repository.Received(1).UpdateAsync(budget, Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_CreatesTheBudgetWhenTheUserHasNone()
    {
        var userId = Guid.NewGuid();
        var repository = Substitute.For<IUserBudgetRepository>();
        repository.GetByUserIdForUpdateAsync(userId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UserBudget?>(null));

        var handler = new SetUserBudgetCommandHandler(repository);

        var result = await handler.Handle(new SetUserBudgetCommand(userId, 25m), CancellationToken.None);

        Assert.NotNull(result);
        Assert.Equal(25m, result!.TotalLimit);
        await repository.Received(1).AddAsync(
            Arg.Is<UserBudget>(created => created.UserId == userId && created.TotalLimit.Amount == 25m),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheLimitIsLoweredBelowTheSpend_KeepsTheSpendAndLeavesNothingAvailable()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(100m));
        budget.TryReserve(Guid.NewGuid(), Money.FromDecimal(2m));
        budget.Commit(budget.Reservations.First().Id, Money.FromDecimal(2m));

        var repository = Substitute.For<IUserBudgetRepository>();
        repository.GetByUserIdForUpdateAsync(userId, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<UserBudget?>(budget));

        var handler = new SetUserBudgetCommandHandler(repository);

        var result = await handler.Handle(new SetUserBudgetCommand(userId, 1m), CancellationToken.None);

        Assert.Equal(2m, result!.Consumed);
        Assert.Equal(0m, result.Available);
        Assert.Equal(1m, result.TotalLimit);
    }

    [Theory]
    [InlineData(-1)]
    [InlineData(1_000_001)]
    public async Task Handle_WhenTheAmountIsOutOfRange_Refuses(decimal amount)
    {
        var repository = Substitute.For<IUserBudgetRepository>();
        var handler = new SetUserBudgetCommandHandler(repository);

        await Assert.ThrowsAsync<ArgumentOutOfRangeException>(
            () => handler.Handle(new SetUserBudgetCommand(Guid.NewGuid(), amount), CancellationToken.None));

        await repository.DidNotReceive().UpdateAsync(Arg.Any<UserBudget>(), Arg.Any<CancellationToken>());
    }
}
