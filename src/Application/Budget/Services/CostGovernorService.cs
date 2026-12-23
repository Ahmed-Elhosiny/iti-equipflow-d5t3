using EquipFlow.Application.Agentic.Abstractions;
using EquipFlow.Application.Budget.Ports;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Options;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using Microsoft.Extensions.Logging;
using AgentTokenUsage = EquipFlow.Application.Agentic.Abstractions.TokenUsage;

namespace EquipFlow.Application.Budget.Services;

public sealed class CostGovernorService(
    IUserBudgetRepository userBudgetRepository,
    IRunSpendRepository runSpendRepository,
    ITransactionManager transactionManager,
    ILogger<CostGovernorService> logger,
    Microsoft.Extensions.Options.IOptions<OpenAIOptions> openAiOptions,
    IModelRouter? modelRouter = null,
    ICachePort? cachePort = null) : ICostGovernor
{
    private const decimal SafetyMargin = 1.2m;
    private static readonly Money DefaultBudgetLimit = Money.FromDecimal(10m);
    private readonly OpenAIOptions _openAIOptions = openAiOptions.Value;
       public async Task<CostGovernorResult> EstimateAndReserveAsync(
        string userId,
        int estimatedTokens,
        string primaryModelName, // CHANGED
        CancellationToken cancellationToken = default,
        string? semanticQuery = null)
    {
        var parsedUserId = ParseUserId(userId);

        try
        {
            // 1. CHECK SEMANTIC CACHE FIRST
            var cacheMatch = cachePort is null
                ? null
                : await cachePort.FindSemanticMatchAsync(semanticQuery, cancellationToken);
                
            if (cacheMatch is not null)
            {
                var budgetForCache = await GetOrCreateBudgetAsync(parsedUserId, cancellationToken);
                return CostGovernorResult.Cached(cacheMatch.Response, 0m, budgetForCache.AvailableAmount.Amount);
            }

            // Resolve primary price from configuration (using prompt rate for conservative pre-flight)
            var primaryPrice = _openAIOptions.ModelPricing.TryGetValue(primaryModelName, out var pricing)
                ? pricing.Prompt
                : _openAIOptions.PromptTokenPricePer1K;

            // 2. BEGIN TRANSACTION FOR PESSIMISTIC LOCKING
            await using var uow = await transactionManager.BeginTransactionAsync(cancellationToken);
            var budget = await GetOrCreateBudgetForUpdateAsync(parsedUserId, cancellationToken);
            
            var primaryCost = EstimateCost(estimatedTokens, primaryPrice);

            // 3. TRY PRIMARY MODEL
            var primaryReservation = await TryReserveAsync(budget, primaryCost, primaryModelName, cancellationToken);
            if (primaryReservation is not null)
            {
                await uow.CommitAsync(cancellationToken);
                return primaryReservation;
            }

            // 4. TRY A CHEAPER MODEL
            //
            // Only a model the router actually names is worth trying. This used to invent a
            // half-price "fallback" route when the router had nothing to offer, which reserved at
            // half the real rate and then charged the full cost at reconciliation: a cheaper model
            // that never answered. If no real cheaper model exists, the run is refused instead.
            var fallbackModel = modelRouter is null
                ? null
                : await modelRouter.GetCheaperModelAsync(primaryPrice, cancellationToken);

            if (fallbackModel is not null && fallbackModel.PricePerThousandTokens < primaryPrice)
            {
                var fallbackCost = EstimateCost(estimatedTokens, fallbackModel.PricePerThousandTokens);
                var fallbackReservation = await TryReserveAsync(budget, fallbackCost, fallbackModel.ModelName, cancellationToken);
                if (fallbackReservation is not null)
                {
                    await uow.CommitAsync(cancellationToken);
                    return fallbackReservation;
                }
                primaryCost = fallbackCost;
            }

            // 5. BLOCKED
            return CostGovernorResult.Blocked(primaryCost.Amount, budget.AvailableAmount.Amount);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Budget store unavailable during pre-flight estimation for user {UserId}. Failing closed.", userId);
            return CostGovernorResult.Blocked(0m, 0m, "budget_store_unavailable");
        }
    }

    private async Task<CostGovernorResult?> TryReserveAsync(
        UserBudget budget,
        Money estimatedCost,
        string modelName,
        CancellationToken cancellationToken)
    {
        var reservationId = Guid.NewGuid();
        if (!budget.TryReserve(reservationId, estimatedCost)) return null;

        await userBudgetRepository.UpdateAsync(budget, cancellationToken);
        logger.LogInformation("Reserved {AmountUsd} USD with model {ModelName} using reservation {ReservationId}.",
            estimatedCost.Amount, modelName, reservationId);

        return CostGovernorResult.Reserved(reservationId, modelName, estimatedCost.Amount, budget.AvailableAmount.Amount);
    }

    private static Money EstimateCost(int estimatedTokens, decimal pricePerThousandTokens) =>
        Money.FromDecimal(estimatedTokens / 1000m * pricePerThousandTokens * SafetyMargin);

            public async Task<bool> ReconcileAsync(
        string userId,
        string reservationId,
        EquipFlow.Domain.Budget.ValueObjects.TokenUsage actualUsage,
        string modelUsed,
        string? runId = null, 
        string? agentRunId = null,
        CancellationToken cancellationToken = default)
    {
        if (!Guid.TryParse(reservationId, out var parsedReservationId)) return false;
        var parsedUserId = ParseUserId(userId);

        try
        {
            await using var uow = await transactionManager.BeginTransactionAsync(cancellationToken);
            var lockedBudget = await userBudgetRepository.GetByUserIdForUpdateAsync(parsedUserId, cancellationToken);
                
            if (lockedBudget is null)
            {
                logger.LogWarning("Unable to reconcile missing reservation {ReservationId} for user {UserId}.", reservationId, userId);
                return false;
            }

            var reservation = lockedBudget.Reservations.FirstOrDefault(item => item.Id == parsedReservationId);
            if (reservation is null)
            {
                logger.LogWarning("Reservation {ReservationId} not found in budget for user {UserId}.", reservationId, userId);
                return false;
            }

            var pricing = _openAIOptions.ModelPricing.TryGetValue(modelUsed, out var modelPricing)
                ? modelPricing
                : (_openAIOptions.PromptTokenPricePer1K, _openAIOptions.CompletionTokenPricePer1K);
                
            var actualCost = Money.FromDecimal(
                actualUsage.PromptTokens / 1000m * pricing.Item1 + actualUsage.CompletionTokens / 1000m * pricing.Item2);

            // A limit that no longer covers what is already consumed, because a manager lowered it
            // while this answer was in flight, must not turn a finished answer into a 503. The commit
            // is capped at what is left (often nothing) instead of throwing.
            var wouldExceedLimit = lockedBudget.ConsumedAmount.Amount
                + actualCost.Amount
                + (lockedBudget.ReservedAmount.Amount - reservation.EstimatedCost.Amount)
                > lockedBudget.TotalLimit.Amount;

            if (wouldExceedLimit)
            {
                logger.LogWarning("Reconciling reservation {ReservationId}: the limit no longer covers the commit. Capping it at the available amount.", reservationId);
                lockedBudget.CommitCapped(parsedReservationId, actualCost);
            }
            else
            {
                lockedBudget.Commit(parsedReservationId, actualCost);
            }
            
            if (!string.IsNullOrWhiteSpace(runId) && Guid.TryParse(runId, out var parsedRunId))
            {
                var spend = new RunSpend(
                    parsedRunId, 
                    lockedBudget.UserId, 
                    reservation.EstimatedCost, 
                    actualCost, 
                    modelUsed,
                    Guid.TryParse(agentRunId, out var parsedAgentRunId) ? parsedAgentRunId : null);
                await runSpendRepository.AddAsync(spend, cancellationToken);
            }

            await userBudgetRepository.UpdateAsync(lockedBudget, cancellationToken);
            await uow.CommitAsync(cancellationToken);
            
            logger.LogInformation("Reconciled reservation {ReservationId} for model {ModelUsed}.", reservationId, modelUsed);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Budget store unavailable during reconciliation for reservation {ReservationId}. Failing closed.", reservationId);
            return false;
        }
    }

    public async Task<bool> CommitAsync(string userId, Guid reservationId, decimal actualUsageCost, string? runId = null, string? agentRunId = null, CancellationToken cancellationToken = default)
    {
        try
        {
            await using var uow = await transactionManager.BeginTransactionAsync(cancellationToken);
            var budget = await GetRequiredBudgetForUpdateAsync(ParseUserId(userId), cancellationToken);
            
            var reservation = budget.Reservations.FirstOrDefault(r => r.Id == reservationId);
            var reservedAmount = reservation?.EstimatedCost ?? Money.FromDecimal(0);

            budget.Commit(reservationId, Money.FromDecimal(actualUsageCost));
            
            if (!string.IsNullOrWhiteSpace(runId) && Guid.TryParse(runId, out var parsedRunId))
            {
                var spend = new RunSpend(
                    parsedRunId, 
                    budget.UserId, 
                    reservedAmount, 
                    Money.FromDecimal(actualUsageCost), 
                    "unknown",
                    Guid.TryParse(agentRunId, out var parsedAgentRunId) ? parsedAgentRunId : null);
                await runSpendRepository.AddAsync(spend, cancellationToken);
            }

            await userBudgetRepository.UpdateAsync(budget, cancellationToken);
            await uow.CommitAsync(cancellationToken);
            return true;
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // FAIL-CLOSED: Log the error and return false
            logger.LogError(ex, "Budget store unavailable during commit for user {UserId} and reservation {ReservationId}. Failing closed.", userId, reservationId);
            return false;
        }
    }

    public async Task ReleaseAsync(string userId, Guid reservationId, CancellationToken cancellationToken = default)
    {
        await using var uow = await transactionManager.BeginTransactionAsync(cancellationToken);
        var budget = await GetRequiredBudgetForUpdateAsync(ParseUserId(userId), cancellationToken);
        budget.Release(reservationId);
        await userBudgetRepository.UpdateAsync(budget, cancellationToken);
        await uow.CommitAsync(cancellationToken);
    }

    public async Task<BudgetCheckResult> CheckBudgetAsync(string userId, EstimatedCost estimatedCost, CancellationToken cancellationToken = default)
    {
        var budget = await GetOrCreateBudgetAsync(ParseUserId(userId), cancellationToken);
        var requestedAmount = Money.FromDecimal(estimatedCost.AmountUsd);
        return budget.AvailableAmount >= requestedAmount
            ? new BudgetCheckResult(true)
            : new BudgetCheckResult(false, "Insufficient budget for the estimated cost.");
    }

    public Task RecordUsageAsync(string userId, AgentTokenUsage usage, string runId, CancellationToken cancellationToken = default) =>
        throw new InvalidOperationException("Usage cannot be recorded without the reservation id returned by EstimateAndReserveAsync.");

    private async Task<UserBudget> GetOrCreateBudgetAsync(Guid userId, CancellationToken cancellationToken)
    {
        var budget = await userBudgetRepository.GetByUserIdAsync(userId, cancellationToken);
        if (budget is not null) return budget;

        var newBudget = new UserBudget(userId, DefaultBudgetLimit);
        await userBudgetRepository.AddAsync(newBudget, cancellationToken);
        await userBudgetRepository.UpdateAsync(newBudget, cancellationToken);
        return newBudget;
    }

    private async Task<UserBudget> GetOrCreateBudgetForUpdateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var budget = await userBudgetRepository.GetByUserIdForUpdateAsync(userId, cancellationToken);
        if (budget is not null) return budget;

        var newBudget = new UserBudget(userId, DefaultBudgetLimit);
        await userBudgetRepository.AddAsync(newBudget, cancellationToken);
        await userBudgetRepository.UpdateAsync(newBudget, cancellationToken);
        return newBudget;
    }

    private async Task<UserBudget> GetRequiredBudgetForUpdateAsync(Guid userId, CancellationToken cancellationToken)
    {
        var budget = await userBudgetRepository.GetByUserIdForUpdateAsync(userId, cancellationToken);
        return budget ?? throw new InvalidOperationException($"No budget exists for user '{userId}'.");
    }

    private static Guid ParseUserId(string userId) =>
        Guid.TryParse(userId, out var parsedUserId) ? parsedUserId : throw new ArgumentException("User id must be a valid GUID.", nameof(userId));
}