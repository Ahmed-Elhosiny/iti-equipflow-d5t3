using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Answers "does the corpus mention this equipment tag?" from the ingested documents themselves,
/// so the answer tracks whatever has actually been indexed rather than a hard-coded plant list.
/// </summary>
public sealed class CorpusTagLookup : ICorpusTagLookup
{
    private readonly EquipFlowDbContext _dbContext;

    public CorpusTagLookup(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlySet<string>> FindKnownAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default)
    {
        var known = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
        if (tags.Count == 0)
        {
            return known;
        }

        foreach (var tag in tags)
        {
            // "P-101" and "P 101" are the same machine written two ways; standards are usually
            // written with a space ("API 682"), so both spellings count as the corpus knowing it.
            var dashed = $"%{tag}%";
            var spaced = $"%{tag.Replace('-', ' ')}%";

            var mentionedInText = await _dbContext.DocumentChunks
                .AsNoTracking()
                .Join(
                    _dbContext.Documents.AsNoTracking(),
                    chunk => chunk.DocumentId,
                    document => document.Id,
                    (chunk, document) => new { Chunk = chunk, Document = document })
                .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
                .Where(candidate => EF.Functions.ILike(candidate.Chunk.Content, dashed)
                    || EF.Functions.ILike(candidate.Chunk.Content, spaced))
                .AnyAsync(cancellationToken);

            if (mentionedInText)
            {
                known.Add(tag);
                continue;
            }

            var mentionedInTitle = await _dbContext.Documents
                .AsNoTracking()
                .Where(document => document.Status == DocumentStatus.Ready)
                .Where(document => EF.Functions.ILike(document.Title, dashed)
                    || EF.Functions.ILike(document.Title, spaced))
                .AnyAsync(cancellationToken);

            if (mentionedInTitle)
            {
                known.Add(tag);
            }
        }

        return known;
    }
}
