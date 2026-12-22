using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

public class UserRepository(EquipFlowDbContext context) : IUserRepository
{
    public async Task<User?> GetByUsernameAsync(string username, CancellationToken ct) =>
        await context.Users.FirstOrDefaultAsync(u => u.Username == username, ct);

    public async Task<User?> GetByIdAsync(Guid id, CancellationToken ct) =>
        await context.Users.FindAsync([id], ct);

    public async Task AddAsync(User user, CancellationToken ct)
    {
        context.Users.Add(user);
        await context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyList<User>> GetAllAsync(CancellationToken ct) =>
        await context.Users.OrderBy(u => u.Username).ToListAsync(ct);

    public async Task<IReadOnlyDictionary<Guid, string>> GetRolesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await context.Users
            .AsNoTracking()
            .Where(account => ids.Contains(account.Id))
            .Select(account => new { account.Id, account.Role })
            .ToDictionaryAsync(row => row.Id, row => row.Role, ct);
    }

    public async Task UpdateAsync(User user, CancellationToken ct)
    {
        context.Users.Update(user);
        await context.SaveChangesAsync(ct);
    }

    public async Task<IReadOnlyDictionary<Guid, string>> GetUsernamesAsync(
        IReadOnlyCollection<Guid> ids,
        CancellationToken ct)
    {
        if (ids.Count == 0)
        {
            return new Dictionary<Guid, string>();
        }

        return await context.Users
            .AsNoTracking()
            .Where(account => ids.Contains(account.Id))
            .Select(account => new { account.Id, account.Username })
            .ToDictionaryAsync(row => row.Id, row => row.Username, ct);
    }

    public async Task RemoveAsync(User user, CancellationToken ct)
    {
        context.Users.Remove(user);
        await context.SaveChangesAsync(ct);
    }

    public async Task<bool> UsernameExistsAsync(string username, CancellationToken ct)
    {
        var normalized = username.Trim().ToLower();
        return await context.Users.AnyAsync(u => u.Username.ToLower() == normalized, ct);
    }
}
