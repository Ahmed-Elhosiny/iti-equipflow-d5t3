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
