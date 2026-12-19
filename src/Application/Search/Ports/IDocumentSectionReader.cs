using EquipFlow.Application.Search.Models;

namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Reads a document's sections in the order they are written.
/// </summary>
public interface IDocumentSectionReader
{
    /// <summary>
    /// Returns the sections of <paramref name="documentIds"/> in document order, at most
    /// <paramref name="take"/> of them.
    /// </summary>
    Task<IReadOnlyList<RetrievedChunk>> ListSectionsAsync(
        IReadOnlyCollection<Guid> documentIds,
        int take,
        CancellationToken cancellationToken = default);
}
