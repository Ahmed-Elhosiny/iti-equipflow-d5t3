using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Answers "does the corpus use this word?" from the indexed documents themselves, using the same
/// Postgres 'english' text-search configuration the keyword retriever uses, so a word is compared
/// against the corpus exactly as retrieval would compare it.
/// </summary>
public sealed class CorpusVocabularyLookup : ICorpusVocabularyLookup
{
    private readonly EquipFlowDbContext _dbContext;

    public CorpusVocabularyLookup(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<bool> AnyTermKnownAsync(
        IReadOnlyCollection<string> terms,
        CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(terms);

        foreach (var term in terms)
        {
            // One lookup per term, stopping at the first hit. A term that is only a stopword in the
            // english configuration produces an empty query and matches nothing, which is why the
            // application layer does not need its own stopword list to be correct.
            var word = term;
            var mentioned = await _dbContext.DocumentChunks
                .AsNoTracking()
                .Join(
                    _dbContext.Documents.AsNoTracking(),
                    chunk => chunk.DocumentId,
                    document => document.Id,
                    (chunk, document) => new { Chunk = chunk, Document = document })
                .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
                .AnyAsync(
                    candidate => EF.Functions
                        .ToTsVector("english", candidate.Chunk.Content)
                        .Matches(EF.Functions.WebSearchToTsQuery("english", word)),
                    cancellationToken);

            if (mentioned)
            {
                return true;
            }
        }

        return false;
    }
}
