using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using MediatR;

namespace EquipFlow.Application.Features.Documents.Commands.IngestDocument;

public sealed class IngestDocumentCommand : IRequest<Guid>
{
    public required Stream FileStream { get; init; }
    public required string FileName { get; init; }
    public required DocumentType Type { get; init; }
    public required DocumentMetadata Metadata { get; init; }

    /// <summary>
    /// Gets the equipment tag the document is filed under, or null for a plant-wide document.
    /// </summary>
    /// <remarks>
    /// Without it the chunk's equipment column is empty, and both retrievers filter on that column
    /// when a query carries an equipment hint, so an uploaded document was invisible to every
    /// filtered search.
    /// </remarks>
    public string? EquipmentId { get; init; }

    /// <summary>Gets the production line the document is filed under, or null for all lines.</summary>
    public string? ProductionLine { get; init; }
}
