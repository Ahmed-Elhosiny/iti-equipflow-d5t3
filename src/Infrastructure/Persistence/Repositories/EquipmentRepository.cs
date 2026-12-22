using EquipFlow.Application.Ports;
using EquipFlow.Domain;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

public sealed class EquipmentRepository(EquipFlowDbContext context) : IEquipmentRepository
{
    public async Task<Equipment?> GetByIdAsync(
        Guid equipmentId,
        CancellationToken cancellationToken = default) =>
        await context.Equipments.FindAsync([equipmentId], cancellationToken);

    public async Task<Equipment?> GetByTagAsync(
        string tag,
        CancellationToken cancellationToken = default)
    {
        var lowered = tag.Trim().ToLower();
        return await context.Equipments
            .FirstOrDefaultAsync(equipment => equipment.Name.ToLower() == lowered, cancellationToken);
    }

    public async Task AddAsync(Equipment equipment, CancellationToken cancellationToken = default)
    {
        context.Equipments.Add(equipment);
        await context.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlySet<string>> FindRegisteredTagsAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (tags.Count == 0)
        {
            return known;
        }

        var lowered = tags.Select(tag => tag.Trim().ToLower()).ToList();

        var names = await context.Equipments
            .AsNoTracking()
            .Where(equipment => lowered.Contains(equipment.Name.ToLower()))
            .Select(equipment => equipment.Name)
            .ToListAsync(cancellationToken);

        foreach (var name in names)
        {
            known.Add(name);
        }

        return known;
    }

    public async Task<IReadOnlyList<Equipment>> GetAllAsync(
        string? line,
        CancellationToken cancellationToken = default)
    {
        var query = context.Equipments.AsQueryable();

        if (!string.IsNullOrWhiteSpace(line))
        {
            query = query.Where(e => e.Line == line);
        }

        return await query.OrderBy(e => e.Name).ToListAsync(cancellationToken);
    }
}