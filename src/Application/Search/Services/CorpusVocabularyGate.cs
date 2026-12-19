using EquipFlow.Application.Search.Ports;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Refuses a question that shares no word with the plant documentation, before retrieval runs.
/// </summary>
/// <remarks>
/// The absent-equipment gate catches a question about a machine the corpus does not have. This one
/// catches the other half of the same hole: a question about something the corpus is not about at
/// all. Neither check looks at a relevance score, which is the point. A passage found by one
/// retriever scores 0.5 whatever its similarity, so "how to bake a cake" and "casing bolt torque"
/// arrive at the threshold looking the same, and the threshold cannot tell them apart.
///
/// The check is deliberately one-sided: it refuses only when not a single content word of the
/// question appears anywhere in the corpus. That makes it weak as a relevance test and strong
/// against false refusals, which is the right way round for a gate that sits in front of every
/// question.
/// </remarks>
public sealed class CorpusVocabularyGate
{
    private readonly ICorpusVocabularyLookup _vocabularyLookup;
    private readonly ILogger<CorpusVocabularyGate>? _logger;

    public CorpusVocabularyGate(
        ICorpusVocabularyLookup vocabularyLookup,
        ILogger<CorpusVocabularyGate>? logger = null)
    {
        _vocabularyLookup = vocabularyLookup ?? throw new ArgumentNullException(nameof(vocabularyLookup));
        _logger = logger;
    }

    /// <summary>
    /// Returns the content words that were checked when none of them appears in the corpus, or
    /// null when the question touches the corpus or carries no content word to check.
    /// </summary>
    public async Task<IReadOnlyList<string>?> FindOutOfCorpusQuestionAsync(
        string? queryText,
        CancellationToken cancellationToken = default)
    {
        var terms = ContentTermExtractor.Extract(queryText);
        if (terms.Count == 0)
        {
            return null;
        }

        bool anyKnown;
        try
        {
            anyKnown = await _vocabularyLookup.AnyTermKnownAsync(terms, cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            // Fail open, for the same reason the absent-equipment gate does: this is a guard in
            // front of retrieval, not a dependency retrieval should die on. A database hiccup must
            // not become a wrong refusal, and a gate that turns itself off silently is worse than
            // one that says so in the log.
            _logger?.LogWarning(
                exception,
                "Out-of-corpus gate could not read the corpus vocabulary and let the question through unchecked.");
            return null;
        }

        return anyKnown ? null : terms;
    }

    /// <summary>
    /// The refusal a caller returns when the question shares no vocabulary with the corpus. It
    /// names the words that were checked, so the screen can show why the question was refused
    /// instead of showing an answer pulled from an unrelated page.
    /// </summary>
    public static string RefusalReason(IReadOnlyList<string> terms) =>
        $"Checked the question's content words ({string.Join(", ", terms)}) against the plant documents: none of them appears in any indexed document. The question is outside what this corpus covers, so it is refused rather than answered from an unrelated passage.";
}
