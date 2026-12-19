using EquipFlow.Domain.Budget.ValueObjects;

namespace EquipFlow.Domain.Budget;

public class UserBudget
{
    private readonly List<BudgetReservation> _reservations = new();

    public Guid Id { get; private set; }
    public Guid UserId { get; private set; }
    public Money TotalLimit { get; private set; }
    public Money ConsumedAmount { get; private set; }
    public DateTimeOffset NextResetDate { get; private set; }
    public IReadOnlyCollection<BudgetReservation> Reservations => _reservations.AsReadOnly();
    public Money ReservedAmount => _reservations.Aggregate(
        Money.FromDecimal(0),
        (total, reservation) => total + reservation.EstimatedCost);
    /// <summary>
    /// What is left to spend: the limit, less what has been consumed and what is currently reserved.
    /// </summary>
    /// <remarks>
    /// Never negative. A manager can lower a limit below what a user has already spent, and before
    /// this the subtraction threw on that state, so the refusal the product is built around surfaced
    /// as a budget-store error instead of a refusal.
    /// </remarks>
    public Money AvailableAmount
    {
        get
        {
            var available = TotalLimit.Amount - ConsumedAmount.Amount - ReservedAmount.Amount;
            return Money.FromDecimal(available < 0 ? 0 : available);
        }
    }

    // Required by EF Core for materialization from the database
    private UserBudget() { }

    public UserBudget(Guid userId, Money totalLimit, int resetDayOfMonth = 1)
    {
        Id = Guid.NewGuid();
        UserId = userId;
        TotalLimit = totalLimit;
        ConsumedAmount = Money.FromDecimal(0);
        NextResetDate = CalculateNextResetDate(DateTimeOffset.UtcNow, resetDayOfMonth);
    }

    public bool TryReserve(Guid reservationId, Money estimatedCost)
    {
        if (_reservations.Any(reservation => reservation.Id == reservationId))
            return false;

        if (AvailableAmount < estimatedCost)
            return false;

        _reservations.Add(new BudgetReservation(reservationId, estimatedCost));
        return true;
    }

    public void Commit(Guid reservationId, Money actualCost)
    {
        var reservation = _reservations.FirstOrDefault(item => item.Id == reservationId)
            ?? throw new InvalidOperationException($"Budget reservation with id {reservationId} was not found.");

        var consumedAmount = ConsumedAmount + actualCost;
        if (consumedAmount + ReservedAmount - reservation.EstimatedCost > TotalLimit)
            throw new InvalidOperationException("Committing the reservation would exceed the total budget limit.");

        _reservations.Remove(reservation);
        ConsumedAmount = consumedAmount;
    }

    public void Release(Guid reservationId)
    {
        var reservation = _reservations.FirstOrDefault(item => item.Id == reservationId);
        if (reservation is not null)
            _reservations.Remove(reservation);
    }

    public bool TryReset(DateTimeOffset currentDate, int resetDayOfMonth = 1)
    {
        if (currentDate < NextResetDate)
            return false;

        ConsumedAmount = Money.FromDecimal(0);
        NextResetDate = CalculateNextResetDate(currentDate, resetDayOfMonth);
        
        // Clear any stale reservations that might have been left behind
        _reservations.Clear();
        
        return true;
    }

    private static DateTimeOffset CalculateNextResetDate(DateTimeOffset currentDate, int resetDayOfMonth)
    {
        var year = currentDate.Year;
        var month = currentDate.Month;
        var maxDayInMonth = DateTime.DaysInMonth(year, month);
        var targetDay = Math.Min(resetDayOfMonth, maxDayInMonth);
        
        var nextReset = new DateTimeOffset(year, month, targetDay, 0, 0, 0, TimeSpan.Zero);
        
        if (nextReset <= currentDate)
        {
            if (month == 12)
            {
                year++;
                month = 1;
            }
            else
            {
                month++;
            }
            
            maxDayInMonth = DateTime.DaysInMonth(year, month);
            targetDay = Math.Min(resetDayOfMonth, maxDayInMonth);
            nextReset = new DateTimeOffset(year, month, targetDay, 0, 0, 0, TimeSpan.Zero);
        }
        
        return nextReset;
    }

    public void CommitCapped(Guid reservationId, Money actualCost)
    {
        var reservation = _reservations.FirstOrDefault(item => item.Id == reservationId)
            ?? throw new InvalidOperationException($"Budget reservation with id {reservationId} was not found.");

        // Arithmetic in decimals, not in Money: a limit that was lowered below what is already
        // consumed makes this difference negative, and Money refuses to be negative.
        var availableForActual = TotalLimit.Amount
            - ConsumedAmount.Amount
            - (ReservedAmount.Amount - reservation.EstimatedCost.Amount);
        var amountToCommit = actualCost.Amount > availableForActual ? availableForActual : actualCost.Amount;
        if (amountToCommit < 0) amountToCommit = 0;

        _reservations.Remove(reservation);
        ConsumedAmount += Money.FromDecimal(amountToCommit);
    }

    public void IncreaseLimit(Money amount)
    {
        TotalLimit += amount;
    }

    /// <summary>
    /// Sets the limit to an absolute amount, in either direction.
    /// </summary>
    /// <remarks>
    /// Lowering it below what has already been consumed is allowed: the spend already happened, and
    /// the effect is that nothing more can be reserved until the limit is raised or the period
    /// resets. Consumed spend is never rewritten by this, so the ledger still says what was spent.
    /// </remarks>
    /// <param name="limit">The new limit.</param>
    public void SetLimit(Money limit)
    {
        TotalLimit = limit;
    }
}