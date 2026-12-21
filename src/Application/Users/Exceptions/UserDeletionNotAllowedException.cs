namespace EquipFlow.Application.Users.Exceptions;

/// <summary>
/// Thrown when the caller may not delete the account they named.
/// </summary>
/// <remarks>
/// The role rule on the route only says who may reach the route. It cannot say whom a Supervisor may
/// delete, because that depends on the account being deleted, and it cannot stop a Manager deleting
/// themselves. The handler decides that here, and the endpoint turns it into a 403 rather than the
/// 404 a missing account gets.
/// </remarks>
public sealed class UserDeletionNotAllowedException(Guid actorId, Guid targetUserId, string reason)
    : Exception(reason)
{
    /// <summary>Gets the account that tried to delete.</summary>
    public Guid ActorId { get; } = actorId;

    /// <summary>Gets the account it tried to delete.</summary>
    public Guid TargetUserId { get; } = targetUserId;
}
