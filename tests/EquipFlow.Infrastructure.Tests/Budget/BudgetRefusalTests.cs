using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.Budget.Services;
using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using EquipFlow.Infrastructure.LLM;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace EquipFlow.Infrastructure.Tests.Budget;

/// <summary>
/// The cost governor has to refuse a run before it starts when the allowance is already spent. It
/// could not, because the cheaper-model route it fell back to was priced at zero and named a model
/// that never answered: a zero reservation always fits, so the run went ahead and the real cost was
/// charged afterwards against a limit with nothing left.
/// </summary>
public sealed class BudgetRefusalTests
{
    private const decimal OneCentLimit = 0.01m;

    [Fact]
    public async Task ASpentAllowanceRefusesTheRunBeforeItStarts()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(OneCentLimit));
        SpendItAll(budget);

        var spends = new RecordingRunSpendRepository();
        var governor = CreateGovernor(new SingleBudgetRepository(budget), spends);

        var result = await governor.EstimateAndReserveAsync(userId.ToString(), 1500, "auto");

        Assert.Equal(CostGovernorStatus.Blocked, result.Status);
        Assert.Equal("budget_exhausted", result.Reason);
        Assert.Null(result.ReservationId);
    }

    [Fact]
    public async Task ARefusedRunReservesNothingAndChargesNothing()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(OneCentLimit));
        SpendItAll(budget);

        var spends = new RecordingRunSpendRepository();
        var governor = CreateGovernor(new SingleBudgetRepository(budget), spends);

        var result = await governor.EstimateAndReserveAsync(userId.ToString(), 1500, "auto");

        Assert.Equal(CostGovernorStatus.Blocked, result.Status);

        // Nothing is held against the limit, nothing is added to it, and no spend row is written:
        // the refusal happened before any model was called, so there is no cost to record.
        Assert.Empty(budget.Reservations);
        Assert.Equal(OneCentLimit, budget.ConsumedAmount.Amount);
        Assert.Equal(0m, budget.AvailableAmount.Amount);
        Assert.Empty(spends.Added);
    }

    [Fact]
    public async Task AnAllowanceWithRoomStillReserves()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(1m));
        var governor = CreateGovernor(new SingleBudgetRepository(budget), new RecordingRunSpendRepository());

        var result = await governor.EstimateAndReserveAsync(userId.ToString(), 1500, "auto");

        Assert.Equal(CostGovernorStatus.Reserved, result.Status);
        Assert.NotNull(result.ReservationId);
        Assert.True(result.EstimatedCost > 0m);
    }

    [Fact]
    public async Task TheRouterOffersNoFreeRoute()
    {
        var router = new BudgetAwareModelRouter(
            Options.Create(new OpenAIOptions()));

        // A price at or below the cheapest hosted rate used to fall through to a route named
        // "Ollama" priced at zero, which is the reservation that always fits.
        var cheap = await router.GetCheaperModelAsync(0.00015m);
        var expensive = await router.GetCheaperModelAsync(0.0025m);

        Assert.Null(cheap);
        Assert.NotNull(expensive);
        Assert.Equal("gpt-4o-mini", expensive!.ModelName);
        Assert.True(expensive.PricePerThousandTokens > 0m);
    }

    private static void SpendItAll(UserBudget budget)
    {
        var reservationId = Guid.NewGuid();
        Assert.True(budget.TryReserve(reservationId, Money.FromDecimal(OneCentLimit)));
        budget.Commit(reservationId, Money.FromDecimal(OneCentLimit));
        Assert.Equal(0m, budget.AvailableAmount.Amount);
    }

    private static CostGovernorService CreateGovernor(
        IUserBudgetRepository budgets,
        IRunSpendRepository spends) =>
        new(
            budgets,
            spends,
            new NoTransactionManager(),
            NullLogger<CostGovernorService>.Instance,
            Options.Create(new OpenAIOptions { Model = "auto" }),
            new BudgetAwareModelRouter(Options.Create(new OpenAIOptions())),
            cachePort: null);

    private sealed class SingleBudgetRepository(UserBudget budget) : IUserBudgetRepository
    {
        public Task<UserBudget?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<UserBudget?>(userId == budget.UserId ? budget : null);

        public Task<UserBudget?> GetByUserIdForUpdateAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<UserBudget?>(userId == budget.UserId ? budget : null);

        public Task<IEnumerable<UserBudget>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<UserBudget>>([budget]);

        public Task AddAsync(UserBudget newBudget, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task UpdateAsync(UserBudget updatedBudget, CancellationToken cancellationToken) => Task.CompletedTask;

        public Task<IEnumerable<UserBudget>> GetBudgetsNeedingResetAsync(
            DateTimeOffset currentDate,
            CancellationToken ct) => Task.FromResult<IEnumerable<UserBudget>>([]);

        public Task<IEnumerable<UserBudget>> GetBudgetsWithStaleReservationsAsync(
            DateTimeOffset cutoffDate,
            CancellationToken ct) => Task.FromResult<IEnumerable<UserBudget>>([]);
    }

    private sealed class RecordingRunSpendRepository : IRunSpendRepository
    {
        public List<RunSpend> Added { get; } = [];

        public Task AddAsync(RunSpend spend, CancellationToken ct)
        {
            Added.Add(spend);
            return Task.CompletedTask;
        }

        public Task<IEnumerable<RunSpend>> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IEnumerable<RunSpend>>([]);

        public Task<IEnumerable<UserBudget>> GetBudgetsWithStaleReservationsAsync(
            DateTimeOffset cutoffDate,
            CancellationToken ct) => Task.FromResult<IEnumerable<UserBudget>>([]);
    }

    private sealed class NoTransactionManager : ITransactionManager
    {
        public Task<IUnitOfWork> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IUnitOfWork>(new NoUnitOfWork());

        private sealed class NoUnitOfWork : IUnitOfWork
        {
            public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;

            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }
}
