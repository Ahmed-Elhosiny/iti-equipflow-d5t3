using MediatR;

namespace EquipFlow.Application.Documents.Queries;

/// <summary>
/// Reads one document's chunks, for the screen that opens a document and reads it.
/// </summary>
/// <param name="DocumentId">The document to read.</param>
public sealed record GetDocumentChunksQuery(Guid DocumentId)
    : IRequest<IReadOnlyList<DocumentChunkDto>?>;

/// <summary>
/// One chunk as the reading view shows it: the text, the section it belongs to and the page.
/// </summary>
/// <param name="Id">The chunk's identifier, stable across reads.</param>
/// <param name="Section">The section the chunk belongs to, as stored with it.</param>
/// <param name="Page">The page it starts on, or null when the file carries no page numbers.</param>
/// <param name="Content">The chunk's text.</param>
public sealed record DocumentChunkDto(Guid Id, string Section, int? Page, string Content);
