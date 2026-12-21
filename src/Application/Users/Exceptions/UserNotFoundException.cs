namespace EquipFlow.Application.Users.Exceptions;

/// <summary>
/// Thrown when an account is asked for by an id that no account holds.
/// </summary>
public sealed class UserNotFoundException(Guid userId)
    : Exception("No account has that id.")
{
    /// <summary>Gets the id that was asked for.</summary>
    public Guid UserId { get; } = userId;
}
