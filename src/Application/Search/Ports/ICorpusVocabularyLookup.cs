namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Answers how much of the corpus uses a word, so the pipeline can tell a question the corpus can
/// answer from a question that only happens to share an ordinary English word with it.
/// </summary>
public interface ICorpusVocabularyLookup
{
    /// <summary>
    /// Number of documents in the corpus that retrieval can search.
    /// </summary>
    Task<int> CountDocumentsAsync(CancellationToken cancellationToken = default);

    /// <summary>
    /// Number of those documents whose text contains <paramref name="term"/>. Zero means the
    /// corpus does not use the word at all.
    /// </summary>
    Task<int> CountDocumentsContainingAsync(
        string term,
        CancellationToken cancellationToken = default);
}
