namespace EquipFlow.Domain.Entities;

public class User
{
    public Guid Id { get; private set; }
    public string Username { get; private set; } = string.Empty;
    public string PasswordHash { get; private set; } = string.Empty;
    public string Role { get; private set; } = string.Empty;
    public bool IsActive { get; private set; }

    /// <summary>
    /// Id of the user who created this account. Null for the accounts that ship with the seed,
    /// which were not created by anybody in the application.
    /// </summary>
    public string? CreatedByUserId { get; private set; }

    /// <summary>When this account was created. Null for the accounts that ship with the seed.</summary>
    public DateTimeOffset? CreatedAtUtc { get; private set; }

    /// <summary>
    /// Takes the account out of service without removing the row.
    /// </summary>
    /// <remarks>
    /// A deleted account is deactivated, never dropped: documents, work orders, approvals and spend
    /// rows point at this id, and removing the row would either orphan them or cascade them away.
    /// The account can no longer sign in, it leaves the crew list, and the auth path refuses a token
    /// it already holds. Everything it already did stays attributed to it.
    /// </remarks>
    public void Deactivate() => IsActive = false;

    /// <summary>
    /// Puts the account back into service. Deactivation is reversible on purpose: it is the default
    /// way to take someone off the floor, so it has to be undoable.
    /// </summary>
    public void Reactivate() => IsActive = true;

    public User(
        Guid id,
        string username,
        string passwordHash,
        string role,
        bool isActive = true,
        string? createdByUserId = null,
        DateTimeOffset? createdAtUtc = null)
    {
        Id = id;
        Username = username;
        PasswordHash = passwordHash;
        Role = role;
        IsActive = isActive;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
    }
}
