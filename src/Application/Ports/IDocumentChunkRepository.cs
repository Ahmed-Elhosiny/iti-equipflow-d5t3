using EquipFlow.Domain.Entities;

namespace EquipFlow.Application.Ports;

public interface IDocumentChunkRepository
{
    Task AddRangeAsync(
        IEnumerable<DocumentChunk> chunks,
        CancellationToken cancellationToken);

    /// <summary>
    /// A document's chunks, for the reading view.
    /// </summary>
    /// <param name="documentId">The document.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>The chunks, ordered by page then by chunk id.</returns>
    Task<IReadOnlyList<DocumentChunk>> GetByDocumentIdAsync(
        Guid documentId,
        CancellationToken cancellationToken);
}