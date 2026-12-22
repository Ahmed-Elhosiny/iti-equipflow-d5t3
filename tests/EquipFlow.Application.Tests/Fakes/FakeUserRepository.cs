using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;

namespace EquipFlow.Application.Tests.Fakes;

/// <summary>
/// Accounts for the handler tests that need to resolve a name. Empty by default: a handler test
/// that does not seed a user gets no name, which is the deleted-account case.
/// </summary>
public sealed class FakeUserRepository : IUserRepository
{
    private readonly Dictionary<Guid, User> accounts = [];

    public void Seed(User user) => accounts[user.Id] = user;

    public Task<User?> GetByUsernameAsync(string username, CancellationToken ct) =>
        Task.FromResult(accounts.Values.FirstOrDefault(account =>
            string.Equals(account.Username, username, StringComparison.OrdinalIgnoreCase)));

    public Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        Task.FromResult(accounts.TryGetValue(id, out var account) ? account : null);

    public Task AddAsync(User user, CancellationToken ct)
    {
        accounts[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task<bool> UsernameExistsAsync(string username, CancellationToken ct) =>
        Task.FromResult(accounts.Values.Any(account =>
            string.Equals(account.Username, username, StringComparison.OrdinalIgnoreCase)));

    public Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct) =>
        Task.FromResult<IReadOnlyList<User>>(accounts.Values.ToList());

    public Task<IReadOnlyDictionary<Guid, string>> GetUsernamesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        var names = accounts
            .Where(entry => ids.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value.Username);
        return Task.FromResult<IReadOnlyDictionary<Guid, string>>(names);
    }

    public Task<IReadOnlyDictionary<Guid, string>> GetRolesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        var roles = accounts
            .Where(entry => ids.Contains(entry.Key))
            .ToDictionary(entry => entry.Key, entry => entry.Value.Role);
        return Task.FromResult<IReadOnlyDictionary<Guid, string>>(roles);
    }

    public Task UpdateAsync(User user, CancellationToken ct)
    {
        accounts[user.Id] = user;
        return Task.CompletedTask;
    }

    public Task RemoveAsync(User user, CancellationToken ct)
    {
        accounts.Remove(user.Id);
        return Task.CompletedTask;
    }
}
