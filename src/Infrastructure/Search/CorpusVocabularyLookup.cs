using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Counts how much of the corpus uses a word, using the same Postgres 'english' text-search
/// configuration the keyword retriever uses, so a word is compared against the corpus exactly as
/// retrieval would compare it, and the count is served by the same GIN index.
/// </summary>
public sealed class CorpusVocabularyLookup : ICorpusVocabularyLookup
{
    private readonly EquipFlowDbContext _dbContext;

    public CorpusVocabularyLookup(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public Task<int> CountDocumentsAsync(CancellationToken cancellationToken = default) =>
        _dbContext.Documents
            .AsNoTracking()
            .CountAsync(document => document.Status == DocumentStatus.Ready, cancellationToken);

    public Task<int> CountDocumentsContainingAsync(
        string term,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(term);

        var word = term;
        return _dbContext.DocumentChunks
            .AsNoTracking()
            .Join(
                _dbContext.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            // A term that is only a stopword in the english configuration produces an empty query
            // and matches nothing, which is why the application layer does not need its own
            // stopword list to be correct.
            .Where(candidate => EF.Functions
                .ToTsVector("english", candidate.Chunk.Content)
                .Matches(EF.Functions.WebSearchToTsQuery("english", word)))
            .Select(candidate => candidate.Document.Id)
            .Distinct()
            .CountAsync(cancellationToken);
    }
}
