namespace EquipFlow.Application.Search.Ports;

/// <summary>
/// Answers whether the corpus knows a piece of equipment.
/// </summary>
public interface ICorpusTagLookup
{
    /// <summary>
    /// Returns the subset of <paramref name="tags"/> that the corpus mentions, either in the
    /// indexed document text or in a document title.
    /// </summary>
    Task<IReadOnlySet<string>> FindKnownAsync(
        IReadOnlyCollection<string> tags,
        CancellationToken cancellationToken = default);
}
