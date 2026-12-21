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
    /// Saves a change to an existing account. Accounts are never removed, only deactivated.
    /// </summary>
    Task UpdateAsync(User user, CancellationToken ct);
}
