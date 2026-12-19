namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Resolves a document code against the corpus.
/// </summary>
public interface ICorpusDocumentCodeLookup
{
    /// <summary>
    /// Returns the documents whose title begins with <paramref name="code"/>. At most two are
    /// returned: a caller only needs to know whether the code names exactly one document.
    /// </summary>
    Task<IReadOnlyList<Guid>> FindByCodeAsync(
        string code,
        CancellationToken cancellationToken = default);
}
