using EquipFlow.Application.Search.Ports;
using Microsoft.Extensions.Logging;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Turns a question written in a document's own words into that document, so it can lead the answer
/// the way a document code does.
/// </summary>
/// <remarks>
/// The rule: a document leads when the question covers at least 80 percent of the content words in
/// its title, the title has at least three content words, and no other document matches as well.
/// That is "the reader named this document by its title", not "this document is relevant": the
/// question still has to be about it for retrieval to answer from it.
///
/// Measured over 46 evaluation cases and 34 questions written to try to break it, the rule fires
/// seven times and every firing is the document a reader would expect: the seal procedure for
/// "How do I replace the mechanical seal on P-101?", for "what does the mechanical seal replacement
/// procedure say about gland torque", for "P-101 mechanical seal replacement procedure"; the MR
/// report for a question that quotes its title; LOTO-001 for "LOTO-001 lockout tagout procedure
/// steps". It does not fire on two-document comparisons, on follow-ups, or on a question that
/// happens to share an equipment tag with several titles.
///
/// The thresholds sit on a plateau rather than a knife edge: 0.67, 0.75 and 0.8 give identical
/// results across those 80 questions, and 0.6 starts firing on questions that compare two
/// documents, which is where it would start being wrong.
/// </remarks>
public sealed class DocumentTitleResolver
{
    /// <summary>How much of a title the question has to cover.</summary>
    public const double MinimumTitleCoverage = 0.8;

    /// <summary>How many content words a title needs before it can be matched at all.</summary>
    public const int MinimumTitleTerms = 3;

    private readonly ICorpusDocumentTitleLookup _lookup;
    private readonly ILogger<DocumentTitleResolver>? _logger;

    public DocumentTitleResolver(
        ICorpusDocumentTitleLookup lookup,
        ILogger<DocumentTitleResolver>? logger = null)
    {
        _lookup = lookup ?? throw new ArgumentNullException(nameof(lookup));
        _logger = logger;
    }

    /// <summary>
    /// Returns the document the question names by its title, or an empty list when it names none or
    /// names two equally.
    /// </summary>
    public async Task<IReadOnlyList<Guid>> ResolveAsync(
        string? queryText,
        CancellationToken cancellationToken = default)
    {
        var questionTerms = ContentTermExtractor.Extract(queryText)
            .Select(TitleWord.Normalise)
            .ToHashSet(StringComparer.Ordinal);

        if (questionTerms.Count == 0)
        {
            return Array.Empty<Guid>();
        }

        IReadOnlyList<CorpusDocumentTitle> documents;
        try
        {
            documents = await _lookup.ListReadyAsync(cancellationToken);
        }
        catch (Exception exception) when (exception is not OperationCanceledException)
        {
            _logger?.LogWarning(
                exception,
                "Title resolver could not read the document titles and let the question through without it.");
            return Array.Empty<Guid>();
        }

        Guid? bestDocument = null;
        double bestCoverage = 0;
        var bestIsShared = false;

        foreach (var document in documents)
        {
            var titleTerms = ContentTermExtractor.Extract(document.Title, MaxTitleTerms)
                .Select(TitleWord.Normalise)
                .ToList();

            if (titleTerms.Count < MinimumTitleTerms)
            {
                continue;
            }

            var covered = titleTerms.Count(questionTerms.Contains);
            var coverage = (double)covered / titleTerms.Count;
            if (coverage < MinimumTitleCoverage)
            {
                continue;
            }

            if (coverage > bestCoverage)
            {
                bestCoverage = coverage;
                bestDocument = document.Id;
                bestIsShared = false;
            }
            else if (coverage.Equals(bestCoverage))
            {
                // Two titles the question names equally: leading with either would be a guess, so
                // neither leads and the question is answered by retrieval.
                bestIsShared = true;
            }
        }

        if (bestDocument is null || bestIsShared)
        {
            return Array.Empty<Guid>();
        }

        return new[] { bestDocument.Value };
    }

    private const int MaxTitleTerms = 16;
}

/// <summary>
/// Reduces a word to the form used to compare a question with a title. A handful of suffix rules,
/// not a stemmer: enough for "replace" to meet "replacement" and "vibrating" to meet "vibration",
/// which is the whole job.
/// </summary>
public static class TitleWord
{
    private static readonly string[] Suffixes =
        ["ings", "ing", "ments", "ment", "ions", "ion", "es", "s", "ed"];

    public static string Normalise(string word)
    {
        var normalised = word.ToLowerInvariant();

        foreach (var suffix in Suffixes)
        {
            if (normalised.Length > suffix.Length + 2
                && normalised.EndsWith(suffix, StringComparison.Ordinal))
            {
                normalised = normalised[..^suffix.Length];
                break;
            }
        }

        return normalised.Length > 3 && normalised.EndsWith('e')
            ? normalised[..^1]
            : normalised;
    }
}
