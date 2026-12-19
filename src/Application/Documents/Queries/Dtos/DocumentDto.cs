namespace EquipFlow.Application.Documents.Queries.Dtos;

/// <summary>
/// A document as the documents screen lists it.
/// </summary>
/// <param name="Id">Identifier of the document.</param>
/// <param name="Title">The document's title.</param>
/// <param name="Type">Document type.</param>
/// <param name="Status">Ingestion status.</param>
/// <param name="Source">Where the document came from.</param>
/// <param name="Section">The section recorded on the document record.</param>
/// <param name="Version">Document version.</param>
/// <param name="Format">File format.</param>
/// <param name="CreatedAt">When the document was ingested.</param>
/// <param name="Equipment">
/// The equipment the document is filed under, read from its chunks, or null when it is plant-wide.
/// </param>
/// <param name="ProductionLine">
/// The production line the document is filed under, read from its chunks, or null for all lines.
/// </param>
public sealed record DocumentDto(
    Guid Id,
    string Title,
    string Type,
    string Status,
    string Source,
    string Section,
    string Version,
    string Format,
    DateTime CreatedAt,
    string? Equipment,
    string? ProductionLine);
