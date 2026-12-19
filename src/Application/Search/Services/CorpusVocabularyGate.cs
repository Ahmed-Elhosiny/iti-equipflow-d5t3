using EquipFlow.Application.Search.Ports;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Refuses a question the corpus does not cover, before retrieval runs.
/// </summary>
/// <remarks>
/// The absent-equipment gate catches a question about a machine the corpus does not have. This one
/// catches the other half of the same hole: a question about something the corpus is not about at
/// all. Neither check looks at a relevance score, which is the point. A passage found by one
/// retriever scores 0.5 whatever its similarity is, so "how to bake a cake" and "casing bolt torque"
/// arrive at the threshold looking the same, and the threshold cannot tell them apart.
///
/// The test is not document frequency. Measured over this corpus, the words that let an unrelated
/// question through are the rarest terms in it: "play" appears in 1 of 30 documents and "name" in
/// 5, while "torque" appears in 11, "boiler" in 8 and "cavitation" in 4. Any frequency cut low
/// enough to exclude the first two also excludes the vocabulary a real question needs. What
/// actually separates the two is whether the corpus uses the question's words at all: the keyword
/// retriever is an AND over the question's terms, so one word the corpus does not have already
/// means the corpus cannot match the question, and the only support left is a word like "play" or
/// "name", which is a bridge rather than a subject.
///
/// So a question is out of corpus when it shares no word with the corpus, or when the only words it
/// shares are too few to carry a subject while it also carries a word the corpus does not use.
/// </remarks>
public sealed class CorpusVocabularyGate
{
    /// <summary>
    /// How many words a question has to share with the corpus for those words to be evidence on
    /// their own, when it also carries a word the corpus does not use.
    /// </summary>
    public const int SufficientSupportTerms = 2;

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
    /// Returns what the gate found when the question is outside the corpus, or null when the
    /// question touches the corpus, carries no content word to check, or the corpus cannot be read.
    /// </summary>
    public async Task<CorpusVocabularyCheck?> FindOutOfCorpusQuestionAsync(
        string? queryText,
        CancellationToken cancellationToken = default)
    {
        var terms = ContentTermExtractor.Extract(queryText);
        if (terms.Count == 0)
        {
            return null;
        }

        int documentCount;
        var support = new List<TermSupport>(terms.Count);
        try
        {
            documentCount = await _vocabularyLookup.CountDocumentsAsync(cancellationToken);
            if (documentCount == 0)
            {
                // Nothing indexed: the empty-retrieval refusal is the right answer for that, not
                // this one, which says something about what the corpus covers.
                return null;
            }

            foreach (var term in terms)
            {
                var documents = await _vocabularyLookup.CountDocumentsContainingAsync(
                    term,
                    cancellationToken);
                support.Add(new TermSupport(term, documents));

                if (support.Count(entry => entry.DocumentCount > 0) >= SufficientSupportTerms)
                {
                    return null;
                }
            }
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

        var present = support.Where(entry => entry.DocumentCount > 0).ToList();
        var absent = support.Where(entry => entry.DocumentCount == 0).ToList();

        if (present.Count >= SufficientSupportTerms)
        {
            return null;
        }

        // Every word is one the corpus uses, so the question is about something the corpus covers
        // even if it is terse ("what causes it", "cavitation"): that is a question for retrieval,
        // not a refusal.
        if (absent.Count == 0)
        {
            return null;
        }

        return new CorpusVocabularyCheck(support, documentCount);
    }

    /// <summary>
    /// The refusal a caller returns when the question is outside the corpus. It names the words it
    /// checked and how many documents use each, so the screen can show why the question was refused
    /// instead of showing an answer pulled from an unrelated page.
    /// </summary>
    public static string RefusalReason(CorpusVocabularyCheck check)
    {
        ArgumentNullException.ThrowIfNull(check);

        var detail = string.Join(
            ", ",
            check.Terms.Select(term => $"{term.Term} in {term.DocumentCount} of {check.DocumentCount} documents"));

        return $"Checked the question's content words against the plant documents: {detail}. The corpus does not cover this question, so it is refused rather than answered from an unrelated passage.";
    }
}

/// <summary>
/// One content word of the question and how many corpus documents use it.
/// </summary>
public sealed record TermSupport(string Term, int DocumentCount);

/// <summary>
/// What the vocabulary gate found for a question it considers outside the corpus.
/// </summary>
public sealed record CorpusVocabularyCheck(
    IReadOnlyList<TermSupport> Terms,
    int DocumentCount);
