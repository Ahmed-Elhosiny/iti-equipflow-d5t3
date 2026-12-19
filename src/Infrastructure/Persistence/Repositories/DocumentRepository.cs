using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

public sealed class DocumentRepository(EquipFlowDbContext context) : IDocumentRepository
{
        public async Task<IReadOnlyList<Document>> GetAllAsync(CancellationToken cancellationToken)
    {
        return await context.Documents
            .OrderByDescending(d => d.CreatedAt)
            .ToListAsync(cancellationToken);
    }
    public async Task AddAsync(Document document, CancellationToken cancellationToken)
    {
        await context.Documents.AddAsync(document, cancellationToken);
    }

    public Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken) =>
        context.Documents
            .Include(document => document.Chunks)
            .FirstOrDefaultAsync(document => document.Id == id, cancellationToken);

    public Task<Document?> GetByContentHashAsync(string contentHash, CancellationToken cancellationToken) =>
        context.Documents
            .FirstOrDefaultAsync(document => document.ContentHash == contentHash, cancellationToken);
    public async Task<IReadOnlyList<DocumentPlacement>> GetPlacementsAsync(
        IReadOnlyList<Guid> documentIds,
        CancellationToken cancellationToken)
    {
        if (documentIds.Count == 0)
        {
            return [];
        }

        var rows = await context.DocumentChunks
            .Where(chunk => documentIds.Contains(chunk.DocumentId))
            .Select(chunk => new { chunk.DocumentId, chunk.EquipmentId, chunk.ProductionLine })
            .ToListAsync(cancellationToken);

        return rows
            .GroupBy(row => row.DocumentId)
            .Select(group => new DocumentPlacement(
                group.Key,
                group.Select(row => row.EquipmentId).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value)),
                group.Select(row => row.ProductionLine).FirstOrDefault(value => !string.IsNullOrWhiteSpace(value))))
            .ToList();
    }

    public async Task UpdateAsync(Document document, CancellationToken cancellationToken)
    {
        await context.SaveChangesAsync(cancellationToken);
    }
    public async Task DeleteAsync(Document document, CancellationToken cancellationToken)
    {
        context.Documents.Remove(document);
        await context.SaveChangesAsync(cancellationToken);
    }
}