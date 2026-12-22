using EquipFlow.Application.Ports;

namespace EquipFlow.Application.Users.Exceptions;

/// <summary>
/// Thrown when an account still has work attached and so cannot be removed outright.
/// </summary>
/// <remarks>
/// This is not a permission problem, it is a fact about the account: work orders, decisions, runs,
/// conversations, machines or logins point at it. Removing the row would leave them pointing at
/// nobody, so the answer is to deactivate the account instead, which keeps the name and the link.
/// </remarks>
public sealed class UserHasHistoryException(Guid targetUserId, string username, UserHistory history)
    : Exception(
        $"'{username}' cannot be deleted: {history.Total} row{(history.Total == 1 ? string.Empty : "s")} still " +
        $"point at it ({history.Describe()}). Deactivate it instead, which keeps its name and its work.")
{
    /// <summary>Gets the account that cannot be deleted.</summary>
    public Guid TargetUserId { get; } = targetUserId;

    /// <summary>Gets what is attached to it.</summary>
    public UserHistory History { get; } = history;
}
