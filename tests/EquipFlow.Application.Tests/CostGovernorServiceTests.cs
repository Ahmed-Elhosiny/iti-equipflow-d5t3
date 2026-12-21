using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.Budget.Services;
using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using BudgetTokenUsage = EquipFlow.Domain.Budget.ValueObjects.TokenUsage;
using EquipFlow.Application.Options;

namespace EquipFlow.Application.Tests;

public sealed class CostGovernorServiceTests
{
   [Fact]
    public async Task EstimateAndReserveAsync_UsesCheaperModelWhenPrimaryDoesNotFit()
    {
        var userId = Guid.NewGuid();
        // Budget is 0.002m. gpt-4o (0.0025/1k) costs 0.009m, which exceeds budget.
        var repository = new FakeUserBudgetRepository(new UserBudget(userId, Money.FromDecimal(0.002m)));
        // Fallback "cheap" is 0.0005/1k -> costs 0.0018m, which fits in 0.002m budget.
        var router = new FakeModelRouter(new ModelRoute("cheap", 0.0005m));
        var service = CreateService(repository, router);

        // Requesting expensive model
        var result = await service.EstimateAndReserveAsync(userId.ToString(), 3000, "gpt-4o");

        Assert.Equal(CostGovernorStatus.Reserved, result.Status);
        Assert.Equal("cheap", result.ModelName);
        Assert.NotNull(result.ReservationId);
        Assert.Equal(0.0018m, result.EstimatedCost);
    }

    [Fact]
    public async Task EstimateAndReserveAsync_ReturnsCacheHitAfterModelsDoNotFit()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeUserBudgetRepository(new UserBudget(userId, Money.FromDecimal(0.01m)));
        var cache = new FakeCachePort(new SemanticCacheMatch("request", "cached answer"));
        var service = CreateService(repository, new FakeModelRouter(null), cache);

        var result = await service.EstimateAndReserveAsync(userId.ToString(), 3000, "gpt-4o-mini", semanticQuery: "request");

        Assert.Equal(CostGovernorStatus.Cached, result.Status);
        Assert.Equal("cached answer", result.CachedResponse);
        Assert.Equal("request", cache.LastQuery);
    }

    [Fact]
    public async Task EstimateAndReserveAsync_ReturnsStructuredRefusalWhenCascadeFails()
    {
        var userId = Guid.NewGuid();
        var repository = new FakeUserBudgetRepository(new UserBudget(userId, Money.FromDecimal(0.0001m)));
        var service = CreateService(repository, new FakeModelRouter(null));

        var result = await service.EstimateAndReserveAsync(userId.ToString(), 3000, "gpt-4o-mini");

        Assert.Equal(CostGovernorStatus.Blocked, result.Status);
        Assert.Equal("budget_exhausted", result.Reason);
        // The cost that could not be covered: 3000 * 0.00015 * 1.2. There is no half-price route to
        // fall back to, because a cheaper model has to be one that really answers.
        Assert.Equal(0.00054m, result.EstimatedCost);
        Assert.Equal(0.0001m, result.RemainingBudget);
    }

    [Fact]
    public async Task ReconcileAsync_WhenActualCostLessThanEstimated_RefundsDifference()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(1m));
        var repository = new FakeUserBudgetRepository(budget);
        var service = CreateService(repository, new FakeModelRouter(null));

        var reservation = await service.EstimateAndReserveAsync(userId.ToString(), 1000, "gpt-4o-mini");

        var reconciled = await service.ReconcileAsync(
            userId.ToString(),
            reservation.ReservationId!.Value.ToString(),
            BudgetTokenUsage.FromActual(100, 100),
            "gpt-4o-mini");

        Assert.True(reconciled);
        Assert.Equal(0.000075m, budget.ConsumedAmount.Amount);
        Assert.Equal(0.999925m, budget.AvailableAmount.Amount);
        Assert.Empty(budget.Reservations);
    }

    [Fact]
    public async Task ReconcileAsync_WhenActualCostMoreThanEstimated_ChargesExtra()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(1m));
        var repository = new FakeUserBudgetRepository(budget);
        var service = CreateService(repository, new FakeModelRouter(null));

        // Act
        var reservation = await service.EstimateAndReserveAsync(userId.ToString(), 1000, "gpt-4o-mini");

        var reconciled = await service.ReconcileAsync(
            userId.ToString(),
            reservation.ReservationId!.Value.ToString(),
            BudgetTokenUsage.FromActual(1000, 1000),
            "gpt-4o-mini");

        Assert.True(reconciled);
        Assert.Equal(0.00075m, budget.ConsumedAmount.Amount);
        Assert.Equal(0.99925m, budget.AvailableAmount.Amount);
        Assert.Empty(budget.Reservations);
    }
        [Fact]
    public async Task EstimateAndReserveAsync_ReturnsCacheHitAndDoesNotReserveBudget_WhenCacheMatches()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var initialBudget = Money.FromDecimal(10m);
        var budget = new UserBudget(userId, initialBudget);
        var repository = new FakeUserBudgetRepository(budget);
        var cache = new FakeCachePort(new SemanticCacheMatch("pump overheating", "Check bearings and coolant."));
        var service = CreateService(repository, new FakeModelRouter(null), cache);

        // Act
        var result = await service.EstimateAndReserveAsync(
            userId.ToString(), 
            3000, 
            "gpt-4o-mini",
            semanticQuery: "pump overheating");

        // Assert
        Assert.Equal(CostGovernorStatus.Cached, result.Status);
        Assert.Equal("Check bearings and coolant.", result.CachedResponse);
        Assert.Equal(0m, result.EstimatedCost); // Zero cost
        Assert.Equal(10m, result.RemainingBudget); // Budget untouched
        Assert.Empty(budget.Reservations); // No reservation created
    }

    [Fact]
    public async Task EstimateAndReserveAsync_ReservesBudget_WhenCacheMisses()
    {
        // Arrange
        var userId = Guid.NewGuid();
        var initialBudget = Money.FromDecimal(10m);
        var budget = new UserBudget(userId, initialBudget);
        var repository = new FakeUserBudgetRepository(budget);
        var cache = new FakeCachePort(null); // Cache miss
        var service = CreateService(repository, new FakeModelRouter(null), cache);

        // Act
        var result = await service.EstimateAndReserveAsync(
            userId.ToString(), 
            3000, 
            "gpt-4o-mini",
            semanticQuery: "unique query");

        // Assert
        Assert.Equal(CostGovernorStatus.Reserved, result.Status);
        Assert.NotNull(result.ReservationId);
        Assert.NotEmpty(budget.Reservations); // Reservation created
        Assert.True(budget.AvailableAmount.Amount < 10m); // Budget reduced
    }
    [Fact]
    public async Task EstimateAndReserveAsync_ReturnsBlocked_WhenBudgetStoreFails()
    {
        var userId = Guid.NewGuid();
        var repository = new ThrowingUserBudgetRepository();
        var service = CreateService(repository, new FakeModelRouter(null));

        // Act
        var result = await service.EstimateAndReserveAsync(userId.ToString(), 3000, "gpt-4o-mini");

        Assert.Equal(CostGovernorStatus.Blocked, result.Status);
        Assert.Equal("budget_store_unavailable", result.Reason);
    }

    [Fact]
    public async Task ReconcileAsync_ReturnsFalse_WhenBudgetStoreFails()
    {
        var userId = Guid.NewGuid();
        var repository = new ThrowingUserBudgetRepository();
        var service = CreateService(repository, new FakeModelRouter(null));

        var reconciled = await service.ReconcileAsync(
            userId.ToString(),
            Guid.NewGuid().ToString(),
            BudgetTokenUsage.FromActual(100, 100),
            "gpt-4o-mini");

        Assert.False(reconciled);
    }

    [Fact]
    public async Task EstimateAndReserveAsync_WhenTheLimitWasLoweredBelowTheSpend_RefusesTheNextAsk()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(100m));
        var repository = new FakeUserBudgetRepository(budget);
        var service = CreateService(repository, new FakeModelRouter(null));

        var first = await service.EstimateAndReserveAsync(userId.ToString(), 1000, "gpt-4o-mini");
        Assert.Equal(CostGovernorStatus.Reserved, first.Status);
        Assert.True(await service.ReconcileAsync(
            userId.ToString(),
            first.ReservationId!.Value.ToString(),
            BudgetTokenUsage.FromActual(1000, 0),
            "gpt-4o-mini"));

        // A manager sets the limit below what has already been spent. The refusal the product is
        // built around has to come back as a refusal, not as a budget-store error.
        budget.SetLimit(Money.FromDecimal(0.00001m));

        var next = await service.EstimateAndReserveAsync(userId.ToString(), 1000, "gpt-4o-mini");

        Assert.Equal(CostGovernorStatus.Blocked, next.Status);
        Assert.Equal(0m, budget.AvailableAmount.Amount);
    }

    [Fact]
    public async Task ReconcileAsync_WhenTheLimitWasLoweredDuringTheAnswer_CapsTheCommitInsteadOfFailing()
    {
        var userId = Guid.NewGuid();
        var budget = new UserBudget(userId, Money.FromDecimal(100m));
        var repository = new FakeUserBudgetRepository(budget);
        var service = CreateService(repository, new FakeModelRouter(null));

        var inFlight = await service.EstimateAndReserveAsync(userId.ToString(), 1000, "gpt-4o-mini");
        Assert.Equal(CostGovernorStatus.Reserved, inFlight.Status);

        // The limit drops below what the reservation is about to commit, while the answer is in
        // flight. The answer already exists, so the commit is capped rather than turned into a 503.
        budget.SetLimit(Money.FromDecimal(0.000001m));

        var reconciled = await service.ReconcileAsync(
            userId.ToString(),
            inFlight.ReservationId!.Value.ToString(),
            BudgetTokenUsage.FromActual(1000, 0),
            "gpt-4o-mini");

        Assert.True(reconciled);
        // Capped at what is left, which is the whole of the lowered limit, and nothing is reserved.
        Assert.Equal(0.000001m, budget.ConsumedAmount.Amount);
        Assert.Equal(0m, budget.AvailableAmount.Amount);
        Assert.Empty(budget.Reservations);
    }

    private static CostGovernorService CreateService(
        IUserBudgetRepository repository,
        IModelRouter router,
        ICachePort? cache = null) =>
    new(
        repository,
        new FakeRunSpendRepository(),
        new FakeTransactionManager(),
        NullLogger<CostGovernorService>.Instance,
        Microsoft.Extensions.Options.Options.Create(new OpenAIOptions()), 
        router,
        cache);

    private sealed class FakeTransactionManager : ITransactionManager
    {
        public Task<IUnitOfWork> BeginTransactionAsync(CancellationToken cancellationToken = default) =>
            Task.FromResult<IUnitOfWork>(new FakeUnitOfWork());

        private sealed class FakeUnitOfWork : IUnitOfWork
        {
            public Task CommitAsync(CancellationToken cancellationToken = default) => Task.CompletedTask;
            public ValueTask DisposeAsync() => ValueTask.CompletedTask;
        }
    }

    private sealed class FakeModelRouter(ModelRoute? route) : IModelRouter
    {
        public Task<ModelRoute?> GetCheaperModelAsync(
            decimal currentPricePerThousandTokens,
            CancellationToken cancellationToken = default) =>
            Task.FromResult(route);
    }

       private sealed class FakeCachePort(SemanticCacheMatch? match) : ICachePort
    {
        public string? LastQuery { get; private set; }
        public string? LastAddedQuery { get; private set; }
        public string? LastAddedResponse { get; private set; }

        public Task AddAsync(string query, string response, CancellationToken cancellationToken = default)
        {
            LastAddedQuery = query;
            LastAddedResponse = response;
            return Task.CompletedTask;
        }

        public Task<SemanticCacheMatch?> FindSemanticMatchAsync(
            string? semanticQuery,
            CancellationToken cancellationToken = default)
        {
            LastQuery = semanticQuery;
            return Task.FromResult(match);
        }
    }

    private sealed class FakeUserBudgetRepository(UserBudget budget) : IUserBudgetRepository
    {
        public Task<UserBudget?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<UserBudget?>(userId == budget.UserId ? budget : null);

        public Task<UserBudget?> GetByUserIdForUpdateAsync(Guid userId, CancellationToken cancellationToken) =>
            Task.FromResult<UserBudget?>(userId == budget.UserId ? budget : null);

        public Task<IEnumerable<UserBudget>> GetAllAsync(CancellationToken cancellationToken) =>
            Task.FromResult<IEnumerable<UserBudget>>(new[] { budget });

        public Task AddAsync(UserBudget newBudget, CancellationToken cancellationToken) =>
            Task.CompletedTask;

        public Task UpdateAsync(UserBudget updatedBudget, CancellationToken cancellationToken) =>
            Task.CompletedTask;
        public Task<IEnumerable<UserBudget>> GetBudgetsNeedingResetAsync(DateTimeOffset currentDate, CancellationToken ct) =>
        Task.FromResult<IEnumerable<UserBudget>>(Array.Empty<UserBudget>());

        public Task<IEnumerable<UserBudget>> GetBudgetsWithStaleReservationsAsync(DateTimeOffset cutoffDate, CancellationToken ct) =>
        Task.FromResult<IEnumerable<UserBudget>>(Array.Empty<UserBudget>());
    }
        private sealed class FakeRunSpendRepository : IRunSpendRepository
    {
        public Task AddAsync(RunSpend spend, CancellationToken ct) => Task.CompletedTask;
        
        public Task<IEnumerable<RunSpend>> GetByUserIdAsync(Guid userId, CancellationToken ct) =>
            Task.FromResult<IEnumerable<RunSpend>>(Array.Empty<RunSpend>());

        public Task<IEnumerable<UserBudget>> GetBudgetsWithStaleReservationsAsync(DateTimeOffset cutoffDate, CancellationToken ct) =>
        Task.FromResult<IEnumerable<UserBudget>>(Array.Empty<UserBudget>());
    }
       private sealed class ThrowingUserBudgetRepository : IUserBudgetRepository
    {
        public Task<UserBudget?> GetByUserIdAsync(Guid userId, CancellationToken cancellationToken) => throw new InvalidOperationException("DB down");
        public Task<UserBudget?> GetByUserIdForUpdateAsync(Guid userId, CancellationToken cancellationToken) => throw new InvalidOperationException("DB down");
        public Task<IEnumerable<UserBudget>> GetAllAsync(CancellationToken cancellationToken) => throw new InvalidOperationException("DB down");
        public Task AddAsync(UserBudget budget, CancellationToken cancellationToken) => throw new InvalidOperationException("DB down");
        public Task UpdateAsync(UserBudget budget, CancellationToken cancellationToken) => throw new InvalidOperationException("DB down");
        public Task<IEnumerable<UserBudget>> GetBudgetsNeedingResetAsync(DateTimeOffset currentDate, CancellationToken ct) => throw new InvalidOperationException("DB down");
        public Task<IEnumerable<UserBudget>> GetBudgetsWithStaleReservationsAsync(DateTimeOffset cutoffDate, CancellationToken ct) => 
        throw new InvalidOperationException("DB down");
    }
    
}

