using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Lists the titles of the ready documents, which is where a seeded document carries its code and
/// its subject: "PM-100 Centrifugal Pump Preventive Maintenance Schedule".
/// </summary>
public sealed class CorpusDocumentTitleLookup : ICorpusDocumentTitleLookup
{
    private readonly EquipFlowDbContext _dbContext;

    public CorpusDocumentTitleLookup(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<CorpusDocumentTitle>> ListReadyAsync(
        CancellationToken cancellationToken = default)
    {
        var rows = await _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Status == DocumentStatus.Ready)
            .Select(document => new { document.Id, document.Title })
            .ToListAsync(cancellationToken);

        return rows
            .Select(row => new CorpusDocumentTitle(row.Id, row.Title))
            .ToList();
    }
}
