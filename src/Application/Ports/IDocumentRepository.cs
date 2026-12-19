using EquipFlow.Domain.Entities;

namespace EquipFlow.Application.Ports;

public interface IDocumentRepository
{
    Task AddAsync(Document document, CancellationToken cancellationToken);

    Task UpdateAsync(Document document, CancellationToken cancellationToken);
    Task DeleteAsync(Document document, CancellationToken cancellationToken);
    Task<Document?> GetByIdAsync(Guid id, CancellationToken cancellationToken);

    Task<Document?> GetByContentHashAsync(string contentHash, CancellationToken cancellationToken);

    Task<IReadOnlyList<Document>> GetAllAsync(CancellationToken cancellationToken);

    /// <summary>
    /// The equipment and production line each document is filed under, read from its chunks.
    /// </summary>
    /// <remarks>
    /// The placement lives on the chunks, not on the document record, so a list that showed a dash
    /// for every row was reading the wrong table. Projected rather than loaded through the chunk
    /// navigation, because a chunk carries a 1024-dimension embedding nobody needs for a list.
    /// </remarks>
    /// <param name="documentIds">The documents to look up.</param>
    /// <param name="cancellationToken">Cancellation token.</param>
    /// <returns>One placement per document that has chunks.</returns>
    Task<IReadOnlyList<DocumentPlacement>> GetPlacementsAsync(
        IReadOnlyList<Guid> documentIds,
        CancellationToken cancellationToken);
}

/// <summary>
/// Where a document is filed: the equipment and line its chunks carry.
/// </summary>
/// <param name="DocumentId">The document.</param>
/// <param name="Equipment">Equipment tag, or null when the document is plant-wide.</param>
/// <param name="ProductionLine">Production line, or null for all lines.</param>
public sealed record DocumentPlacement(Guid DocumentId, string? Equipment, string? ProductionLine);