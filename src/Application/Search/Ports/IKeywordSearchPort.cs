using EquipFlow.Application.Search.Models;
using EquipFlow.Domain.Search;

namespace EquipFlow.Application.Search.Ports;

public interface IKeywordSearchPort
{
    Task<IReadOnlyList<RetrievedChunk>> SearchAsync(
        SearchQuery query,
        CancellationToken cancellationToken = default);

    /// <summary>
    /// Ranks the chunks of <paramref name="documentIds"/> that use any of <paramref name="terms"/>,
    /// best first. This is the search the reader asks for when they name a document: it ranks
    /// inside that document instead of asking every document to match every word.
    /// </summary>
    Task<IReadOnlyList<RetrievedChunk>> SearchWithinDocumentsAsync(
        IReadOnlyList<string> terms,
        IReadOnlyCollection<Guid> documentIds,
        int take,
        CancellationToken cancellationToken = default);
}
