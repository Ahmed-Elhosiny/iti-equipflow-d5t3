using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using EquipFlow.Domain.Entities;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Persistence.Repositories;

public sealed class DocumentChunkRepository(EquipFlowDbContext context) : IDocumentChunkRepository
{
    public async Task AddRangeAsync(
        IEnumerable<DocumentChunk> chunks,
        CancellationToken cancellationToken)
    {
        await context.DocumentChunks.AddRangeAsync(chunks, cancellationToken);
    }

    public async Task<IReadOnlyList<DocumentChunk>> GetByDocumentIdAsync(
        Guid documentId,
        CancellationToken cancellationToken) =>
        await context.DocumentChunks
            .AsNoTracking()
            .Where(chunk => chunk.DocumentId == documentId)
            .OrderBy(chunk => chunk.Metadata.PageNumber)
            .ThenBy(chunk => chunk.Id)
            .ToListAsync(cancellationToken);
}
