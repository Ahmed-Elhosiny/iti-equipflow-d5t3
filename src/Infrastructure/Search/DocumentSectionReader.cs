using EquipFlow.Application.Search.Models;
using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.Search;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Reads a named document's sections in document order, which is the order a procedure is meant to
/// be read in.
/// </summary>
/// <remarks>
/// No score: these sections are here because the reader named the document, not because they
/// matched anything, and inventing a number for them would put a number on screen that nothing
/// measured. The page number is the section's page, and pages increase with the sections, so
/// ordering by it is ordering by position in the document.
/// </remarks>
public sealed class DocumentSectionReader : IDocumentSectionReader
{
    private readonly EquipFlowDbContext _dbContext;

    public DocumentSectionReader(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<RetrievedChunk>> ListSectionsAsync(
        IReadOnlyCollection<Guid> documentIds,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(documentIds);

        if (documentIds.Count == 0 || take <= 0)
        {
            return Array.Empty<RetrievedChunk>();
        }

        var ids = documentIds.ToList();

        var rows = await _dbContext.DocumentChunks
            .AsNoTracking()
            .Join(
                _dbContext.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            .Where(candidate => ids.Contains(candidate.Chunk.DocumentId))
            .OrderBy(candidate => candidate.Chunk.Metadata.PageNumber)
            .ThenBy(candidate => candidate.Chunk.Id)
            .Take(take)
            .Select(candidate => new
            {
                ChunkId = candidate.Chunk.Id,
                DocumentId = candidate.Chunk.DocumentId,
                Content = candidate.Chunk.Content,
                PageNumber = candidate.Chunk.Metadata.PageNumber,
                Section = candidate.Chunk.Metadata.Section,
                DocumentTitle = candidate.Document.Title
            })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new RetrievedChunk(
                row.ChunkId,
                row.DocumentId,
                row.Content,
                0,
                Citation.Create(
                    row.DocumentId,
                    row.DocumentTitle,
                    row.PageNumber is > 0 ? row.PageNumber : null,
                    row.Section)))
            .ToList();
    }
}
