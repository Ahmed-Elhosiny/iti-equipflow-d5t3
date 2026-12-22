using EquipFlow.Domain.Constants;

namespace EquipFlow.Application.WorkOrders;

/// <summary>
/// Who decides a work order once it is submitted.
/// </summary>
/// <remarks>
/// The rule is conditional rather than a flat role matrix: an order an Engineer raised is decided by a
/// Supervisor, and everything else is decided by an Engineer. Nobody decides their own order, whatever
/// their role, so an Engineer's own submission skips him and lands with the Supervisor.
///
/// The raiser's role is read from the account rather than stored on the order. Accounts are
/// deactivated rather than deleted, so the account behind a raised order still resolves; that is what
/// keeps this rule expressible without a schema change.
/// </remarks>
public static class WorkOrderApprovalRouting
{
    /// <summary>
    /// Gets the role that decides an order raised by someone in <paramref name="raiserRole"/>.
    /// </summary>
    public static string DecidingRoleFor(string? raiserRole) =>
        string.Equals(raiserRole, Roles.Engineer, StringComparison.OrdinalIgnoreCase)
            ? Roles.Supervisor
            : Roles.Engineer;

    /// <summary>
    /// True when this caller is the one the order is waiting on: the routed role, and not the author.
    /// </summary>
    public static bool CanDecide(
        string? raiserUserId,
        string? raiserRole,
        string? reviewerUserId,
        string? reviewerRole)
    {
        if (string.IsNullOrWhiteSpace(reviewerUserId) || string.IsNullOrWhiteSpace(reviewerRole))
        {
            return false;
        }

        if (string.Equals(raiserUserId, reviewerUserId, StringComparison.OrdinalIgnoreCase))
        {
            return false;
        }

        return string.Equals(DecidingRoleFor(raiserRole), reviewerRole, StringComparison.OrdinalIgnoreCase);
    }
}

/// <summary>
/// Raised when a caller tries to decide an order that is not waiting on them: their own order, or one
/// routed to the other approving role.
/// </summary>
public sealed class WorkOrderApprovalNotYoursException(string message) : Exception(message);
