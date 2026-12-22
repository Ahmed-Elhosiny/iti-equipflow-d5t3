using EquipFlow.Domain.Entities;

namespace EquipFlow.Application.Ports;

public interface IUserRepository
{
    Task<User?> GetByUsernameAsync(string username, CancellationToken ct);
    Task<User?> GetByIdAsync(Guid id, CancellationToken ct);
    Task AddAsync(User user, CancellationToken ct);

    /// <summary>
    /// True when an account already uses this username, ignoring case.
    /// </summary>
    Task<bool> UsernameExistsAsync(string username, CancellationToken ct);

    /// <summary>
    /// Every account, ordered by username, for the manager's crew view.
    /// </summary>
    Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct);

    /// <summary>
    /// Looks up the usernames of a set of accounts in one call, for rows that carry a user id.
    /// </summary>
    /// <param name="ids">The accounts to name.</param>
    /// <param name="ct">Cancellation token for the lookup.</param>
    /// <returns>Id to username, for the ids that still exist. A missing id is a deleted account.</returns>
    Task<IReadOnlyDictionary<Guid, string>> GetUsernamesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct);

    /// <summary>
    /// Looks up the roles of a set of accounts in one call, so a rule that depends on the raiser's
    /// role does not cost a query per row.
    /// </summary>
    /// <param name="ids">The accounts to look up.</param>
    /// <param name="ct">Cancellation token for the lookup.</param>
    /// <returns>Id to role, for the ids that still exist.</returns>
    Task<IReadOnlyDictionary<Guid, string>> GetRolesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct);

    /// <summary>
    /// Saves a change to an existing account. Deactivation is the default way to take an account out
    /// of service; a hard delete is only allowed when nothing points at the account.
    /// </summary>
    Task UpdateAsync(User user, CancellationToken ct);

    /// <summary>
    /// Removes the row. Only for an account with no history attached: the caller checks that first.
    /// </summary>
    Task RemoveAsync(User user, CancellationToken ct);
}
