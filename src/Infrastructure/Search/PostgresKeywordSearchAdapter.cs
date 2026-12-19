using EquipFlow.Application.Search.Models;
using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.Search;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

public sealed class PostgresKeywordSearchAdapter : IKeywordSearchPort
{
    private readonly EquipFlowDbContext _dbContext;

    public PostgresKeywordSearchAdapter(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchWithinDocumentsAsync(
        IReadOnlyList<string> terms,
        IReadOnlyCollection<Guid> documentIds,
        int take,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(terms);
        ArgumentNullException.ThrowIfNull(documentIds);

        if (terms.Count == 0 || documentIds.Count == 0 || take <= 0)
        {
            return Array.Empty<RetrievedChunk>();
        }

        // Any term, not every term. The whole-question search ANDs its words, which is why a
        // question written the way a person speaks it ("What steps and PPE does LOTO-001 require
        // before I open a pump?") matches no chunk anywhere; inside the document the reader named,
        // the chunks that use most of those words are exactly the ones they are asking for.
        var anyOfTerms = string.Join(" or ", terms);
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
            .Where(candidate => EF.Functions
                .ToTsVector("english", candidate.Chunk.Content)
                .Matches(EF.Functions.WebSearchToTsQuery("english", anyOfTerms)))
            .Select(candidate => new
            {
                ChunkId = candidate.Chunk.Id,
                DocumentId = candidate.Chunk.DocumentId,
                Content = candidate.Chunk.Content,
                PageNumber = candidate.Chunk.Metadata.PageNumber,
                Section = candidate.Chunk.Metadata.Section,
                DocumentTitle = candidate.Document.Title,
                Rank = EF.Functions
                    .ToTsVector("english", candidate.Chunk.Content)
                    .Rank(EF.Functions.WebSearchToTsQuery("english", anyOfTerms))
            })
            .OrderByDescending(row => row.Rank)
            .ThenBy(row => row.ChunkId)
            .Take(take)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row =>
            {
                var score = double.IsNaN(row.Rank) || double.IsInfinity(row.Rank) ? 0.0 : (double)row.Rank;

                return new RetrievedChunk(
                    row.ChunkId,
                    row.DocumentId,
                    row.Content,
                    score,
                    Citation.Create(
                        row.DocumentId,
                        row.DocumentTitle,
                        row.PageNumber is > 0 ? row.PageNumber : null,
                        row.Section));
            })
            .ToList();
    }

    public async Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        SearchQuery query,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(query);

        // Was inverted: a valid type was discarded and an invalid one filtered to the first enum
        // member, so every caller that passed a document type got no type filter at all.
        var documentType = DocumentTypeFilter.Resolve(query.Filters.DocumentType);

        // Capture query text locally to ensure it is passed cleanly as a SQL parameter
        var queryText = query.QueryText;

        var candidates = _dbContext.DocumentChunks
            .AsNoTracking()
            .Join(
                _dbContext.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready);

        if (query.Filters.EquipmentId is not null && !query.Filters.EquipmentId.Equals("unknown", StringComparison.OrdinalIgnoreCase))
        {
            candidates = candidates.Where(candidate =>
            candidate.Chunk.EquipmentId == query.Filters.EquipmentId);
        }

        if (documentType.HasValue)
        {
            // FIX: Capture the value type directly to avoid EF Core closure evaluation bugs 
            // when the original string filter was invalid and documentType is null.
            var docTypeValue = documentType.Value; 
            candidates = candidates.Where(candidate =>
                candidate.Document.Type == docTypeValue);
        }

        if (query.Filters.ProductionLine is not null)
        {
            candidates = candidates.Where(candidate =>
                candidate.Chunk.ProductionLine == query.Filters.ProductionLine);
        }

        if (query.Filters.DocumentVersion is not null)
        {
            candidates = candidates.Where(candidate =>
                candidate.Document.Metadata.Version == query.Filters.DocumentVersion);
        }

        var rows = await candidates
            // The english configuration drops stopwords and stems both sides, so "what is the NPSH
            // required at rated flow" is a query about npsh, flow and pressure rather than a query
            // that also demands the words "what", "is" and "the" inside one 500 character chunk.
            // It is still an AND over the remaining terms: every content word has to appear, which
            // is what keeps the fused score meaningful. A question made only of stopwords produces
            // an empty tsquery and matches nothing, which is the right answer for it.
            // EF.Functions MUST be inside the expression tree to translate to SQL
            .Where(candidate => EF.Functions
                .ToTsVector("english", candidate.Chunk.Content)
                .Matches(EF.Functions.WebSearchToTsQuery("english", queryText)))
            .Select(candidate => new
            {
                ChunkId = candidate.Chunk.Id,
                DocumentId = candidate.Chunk.DocumentId,
                Content = candidate.Chunk.Content,
                PageNumber = candidate.Chunk.Metadata.PageNumber,
                Section = candidate.Chunk.Metadata.Section,
                DocumentTitle = candidate.Document.Title,
                Rank = EF.Functions
                    .ToTsVector("english", candidate.Chunk.Content)
                    .Rank(EF.Functions.WebSearchToTsQuery("english", queryText))
            })
            .OrderByDescending(row => row.Rank)
            .ThenBy(row => row.ChunkId)
            .Take(query.TopK)
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => 
            {
                // Ensure rank is finite to satisfy RetrievedChunk constructor guard clauses
                var score = double.IsNaN(row.Rank) || double.IsInfinity(row.Rank) ? 0.0 : (double)row.Rank;
                
                return new RetrievedChunk(
                    row.ChunkId,
                    row.DocumentId,
                    row.Content,
                    score,
                    Citation.Create(
                        row.DocumentId,
                        row.DocumentTitle,
                        row.PageNumber is > 0 ? row.PageNumber : null,
                        row.Section));
            })
            .ToList();
    }
}
