namespace EquipFlow.Application.Budget.Exceptions;

/// <summary>
/// Thrown when the person who asked for a higher allowance is also the person reviewing the ask.
/// </summary>
/// <remarks>
/// The role rule on the review route lets a Manager or a Supervisor review, and a Manager may hold
/// both the request and the review power, so the rule alone would let someone approve their own
/// increase. The handler refuses that here rather than leaving it to the caller to check, and the
/// endpoint turns it into a 403 instead of the 404 a missing request gets.
/// </remarks>
public sealed class BudgetRequestSelfReviewException(Guid userId)
    : Exception("A budget increase request cannot be reviewed by the person who made it.")
{
    /// <summary>Gets the user who both asked and tried to review.</summary>
    public Guid UserId { get; } = userId;
}
