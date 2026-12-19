namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Lists the titles of the documents retrieval can search, so a question written in a document's
/// own words can lead with that document.
/// </summary>
public interface ICorpusDocumentTitleLookup
{
    Task<IReadOnlyList<CorpusDocumentTitle>> ListReadyAsync(
        CancellationToken cancellationToken = default);
}

/// <summary>
/// A document's identifier and the title a question can match against.
/// </summary>
public sealed record CorpusDocumentTitle(Guid Id, string Title);
