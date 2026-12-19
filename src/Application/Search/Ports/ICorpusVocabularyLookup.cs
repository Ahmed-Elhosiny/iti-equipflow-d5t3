namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Answers whether the corpus uses any of the words in a question.
/// </summary>
public interface ICorpusVocabularyLookup
{
    /// <summary>
    /// Returns true when at least one of <paramref name="terms"/> appears in an indexed document
    /// of the corpus. Stops at the first match, because the caller only asks whether the question
    /// touches the corpus at all.
    /// </summary>
    Task<bool> AnyTermKnownAsync(
        IReadOnlyCollection<string> terms,
        CancellationToken cancellationToken = default);
}
