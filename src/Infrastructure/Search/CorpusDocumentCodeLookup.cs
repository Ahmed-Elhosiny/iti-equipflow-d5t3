using EquipFlow.Application.Search.Ports;
using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Search;

/// <summary>
/// Resolves a document code by matching the start of a document's title, which is where the seeded
/// documents carry it: "LOTO-001 Plant Lockout Tagout Procedure", "PM-100 Centrifugal Pump
/// Preventive Maintenance Schedule".
/// </summary>
/// <remarks>
/// The match is a title prefix, so a code that is only mentioned inside another document does not
/// resolve. Both spellings of the separator count, because "MCC 3B" is written with a space and
/// "LOTO-001" with a dash.
/// </remarks>
public sealed class CorpusDocumentCodeLookup : ICorpusDocumentCodeLookup
{
    private readonly EquipFlowDbContext _dbContext;

    public CorpusDocumentCodeLookup(EquipFlowDbContext dbContext)
    {
        _dbContext = dbContext;
    }

    public async Task<IReadOnlyList<Guid>> FindByCodeAsync(
        string code,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(code);

        var dashed = $"{code} %";
        var spaced = $"{code.Replace('-', ' ')} %";

        return await _dbContext.Documents
            .AsNoTracking()
            .Where(document => document.Status == DocumentStatus.Ready)
            .Where(document => EF.Functions.ILike(document.Title, dashed)
                || EF.Functions.ILike(document.Title, spaced))
            // Two rows are enough to tell "exactly one document" from "several".
            .Take(2)
            .Select(document => document.Id)
            .ToListAsync(cancellationToken);
    }
}
