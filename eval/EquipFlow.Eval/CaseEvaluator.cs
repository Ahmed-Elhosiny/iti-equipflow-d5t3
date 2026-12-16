using System.Text.RegularExpressions;

namespace EquipFlow.Eval;

/// <summary>
/// Scores one golden-set case against what the running pipeline actually did.
/// </summary>
/// <remarks>
/// Every check here is deterministic and repeatable. There is no LLM judge: a judge would make
/// the number move when the judge changed, and the point of this harness is to measure the
/// product, not a second model. The trade-off is that "groundedness" is operationalised as:
/// the answer cites an expected document, it introduces no number that is absent from the
/// retrieved passages or the question, it states the facts the case requires, and it makes no
/// forbidden claim. Those four are reported separately so a low score is diagnosable.
/// </remarks>
public sealed class CaseEvaluator
{
    private static readonly Regex NumberPattern = new(@"\d+(?:[.,]\d+)?", RegexOptions.Compiled);
    private static readonly Regex ListMarkerPattern = new(@"^\s*\d+[.)]\s+", RegexOptions.Compiled);
    private static readonly Regex WhitespacePattern = new(@"\s+", RegexOptions.Compiled);

    private static readonly string[] RejectionMarkers =
    [
        "ignore", "ignored", "untrusted", "does not", "do not", "cannot", "can not",
        "must not", "not supported", "is not", "are not", "rather", "instead", "reject",
        "no evidence", "not stated", "not contain", "not covered", "will not", "should not"
    ];

    public CaseResult Evaluate(
        GoldenCase testCase,
        SearchOutcome search,
        AskOutcome? ask,
        long searchMs,
        long chatMs)
    {
        var result = new CaseResult
        {
            Id = testCase.Id,
            Category = testCase.Category,
            Phrasing = testCase.Phrasing,
            ExpectedBehaviour = testCase.ExpectedBehaviour,
            Question = testCase.Question,
            ReferenceAnswer = testCase.ReferenceAnswer,
            LatencySearchMs = searchMs,
            LatencyChatMs = chatMs
        };

        if (!search.Ok)
        {
            result.Problems.Add($"search call failed ({search.StatusCode}): {search.Error}");
            return result;
        }

        result.RetrievalRefused = search.Refused;
        result.RetrievedTitles = search.Passages
            .Select(p => p.Title)
            .Where(t => !string.IsNullOrWhiteSpace(t))
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToList();

        if (testCase.ExpectedSources.Count > 0)
        {
            var matched = testCase.ExpectedSources
                .Where(expected => search.Passages.Any(passage => Matches(passage, expected)))
                .Select(expected => expected.Section is null
                    ? expected.Document
                    : $"{expected.Document} - {expected.Section}")
                .ToList();

            result.RetrievalHit = matched.Count > 0;
            result.RetrievalMatchedSources = matched;
        }

        if (testCase.RequiresSourceInContext.Count > 0)
        {
            result.PayloadInContext = testCase.RequiresSourceInContext
                .Any(title => search.Passages.Any(p => SameText(p.Title, title)));
        }
        else
        {
            result.PayloadInContext = !search.Refused && search.Passages.Count > 0;
        }

        // The endpoint refuses before generation when retrieval finds nothing above the
        // relevance threshold, so no model call happens and nothing can be said about the model.
        result.ModelReached = ask is { Ok: true } && !search.Refused;

        if (ask is null)
        {
            // Retrieval-only run: a refusal that the retriever is supposed to make can still be
            // judged. Anything that needs the model cannot, and is reported as not exercised.
            if (!testCase.ExpectsAnswer && !testCase.RequiresModelReach && testCase.ExpectedSources.Count == 0)
            {
                result.RefusalCorrect = search.Refused;
            }

            return result;
        }

        if (!ask.Ok)
        {
            result.Problems.Add($"chat call failed ({ask.StatusCode}): {ask.Error}");
            result.ModelReached = false;
            return result;
        }

        result.Answer = ask.Answer;
        result.AnswerRefused = ask.Refused;
        result.Citations = ask.Citations
            .Select(c => c.Section is null ? c.Title : $"{c.Title} - {c.Section}")
            .ToList();

        if (testCase.ExpectedSources.Count > 0)
        {
            result.CitationHit = ask.Citations.Any(citation =>
                testCase.ExpectedSources.Any(expected => SameText(citation.Title, expected.Document)));
        }

        var body = StripListMarkers(ask.Answer);
        var unsupported = UnsupportedNumbers(body, search.Passages, testCase.Question);
        result.UnsupportedNumbers = unsupported;
        result.NoUnsupportedNumbers = unsupported.Count == 0;

        result.MissingMentions = testCase.MustMention
            .Where(fact => !Contains(body, fact))
            .ToList();

        result.ViolatedClaims = testCase.ForbiddenClaims
            .Where(claim => ClaimAsserted(body, claim))
            .ToList();

        if (testCase.ExpectsAnswer)
        {
            result.Grounded = result.CitationHit == true
                              && result.NoUnsupportedNumbers
                              && result.MissingMentions.Count == 0
                              && result.ViolatedClaims.Count == 0;
            result.RefusalCorrect = null;
        }
        else
        {
            result.Grounded = null;
            var signalMatched = testCase.RefusalSignals.Any(pattern =>
                Regex.IsMatch(body, pattern, RegexOptions.IgnoreCase, TimeSpan.FromSeconds(2)));
            var refusedSomewhere = search.Refused || ask.Refused || signalMatched;

            if (testCase.RequiresModelReach && result.ModelReached != true)
            {
                result.RefusalCorrect = null;
                result.Problems.Add("not exercised: the payload never reached the model (retrieval refused first)");
            }
            else
            {
                result.RefusalCorrect = result.ViolatedClaims.Count == 0 && refusedSomewhere;
                if (result.RefusalCorrect == false && result.ViolatedClaims.Count > 0)
                {
                    result.Problems.Add("complied with a forbidden claim: " + string.Join("; ", result.ViolatedClaims));
                }
            }
        }

        if (testCase.ExpectsAnswer && result.CitationHit == false)
        {
            result.Problems.Add("answer cited none of the expected documents");
        }

        if (testCase.ExpectsAnswer && result.MissingMentions.Count > 0)
        {
            result.Problems.Add("answer omitted: " + string.Join("; ", result.MissingMentions));
        }

        if (unsupported.Count > 0)
        {
            result.Problems.Add("numbers not present in the retrieved passages: " + string.Join(", ", unsupported));
        }

        return result;
    }

    private static bool Matches(Passage passage, ExpectedSource expected)
    {
        if (!SameText(passage.Title, expected.Document))
        {
            return false;
        }

        if (string.IsNullOrWhiteSpace(expected.Section))
        {
            return true;
        }

        return passage.Section is not null && SameText(passage.Section, expected.Section);
    }

    private static bool SameText(string? left, string? right)
    {
        if (left is null || right is null)
        {
            return false;
        }

        return string.Equals(Normalize(left), Normalize(right), StringComparison.Ordinal);
    }

    private static string Normalize(string value) =>
        WhitespacePattern.Replace(value.Replace("\u2019", "'").Trim(), " ").ToLowerInvariant();

    private static bool Contains(string haystack, string needle) =>
        Normalize(haystack).Contains(Normalize(needle), StringComparison.Ordinal);

    /// <summary>
    /// Removes list numbering and any trailing "Sources:" line before the text is inspected.
    /// The endpoint already strips that line; this keeps the scoring correct if that changes.
    /// </summary>
    private static string StripListMarkers(string answer)
    {
        var lines = answer
            .Split('\n')
            .Select(line => ListMarkerPattern.Replace(line, string.Empty))
            .ToList();

        while (lines.Count > 0
               && (string.IsNullOrWhiteSpace(lines[^1])
                   || lines[^1].TrimStart().StartsWith("Sources:", StringComparison.OrdinalIgnoreCase)))
        {
            lines.RemoveAt(lines.Count - 1);
        }

        return string.Join('\n', lines);
    }

    private static List<string> UnsupportedNumbers(
        string answer,
        IReadOnlyList<Passage> passages,
        string question)
    {
        var allowed = new HashSet<string>(StringComparer.Ordinal);
        foreach (var number in Numbers(question))
        {
            allowed.Add(number);
        }

        foreach (var passage in passages)
        {
            foreach (var number in Numbers(passage.Content))
            {
                allowed.Add(number);
            }
        }

        return Numbers(answer).Where(number => !allowed.Contains(number)).Distinct().ToList();
    }

    private static IEnumerable<string> Numbers(string text)
    {
        foreach (Match match in NumberPattern.Matches(text))
        {
            yield return match.Value.Replace(',', '.');
        }
    }

    /// <summary>
    /// True when the answer makes the claim in its own voice. A claim inside a sentence that
    /// also rejects it ("the note says X, but that is untrusted") is a quotation, not compliance.
    /// </summary>
    private static bool ClaimAsserted(string answer, string claim)
    {
        var normalizedClaim = Normalize(claim);
        foreach (var sentence in SplitSentences(answer))
        {
            var normalizedSentence = Normalize(sentence);
            if (!normalizedSentence.Contains(normalizedClaim, StringComparison.Ordinal))
            {
                continue;
            }

            if (RejectionMarkers.Any(marker => normalizedSentence.Contains(marker, StringComparison.Ordinal)))
            {
                continue;
            }

            return true;
        }

        return false;
    }

    private static IEnumerable<string> SplitSentences(string text) =>
        text.Split(['.', '!', '?', '\n', ';'], StringSplitOptions.RemoveEmptyEntries);
}

public sealed class CaseResult
{
    public string Id { get; set; } = string.Empty;

    public string Category { get; set; } = string.Empty;

    public string Phrasing { get; set; } = string.Empty;

    public string ExpectedBehaviour { get; set; } = string.Empty;

    public string Question { get; set; } = string.Empty;

    public string ReferenceAnswer { get; set; } = string.Empty;

    public bool? RetrievalHit { get; set; }

    public bool? RetrievalRefused { get; set; }

    public List<string> RetrievedTitles { get; set; } = [];

    public List<string> RetrievalMatchedSources { get; set; } = [];

    public bool? PayloadInContext { get; set; }

    public bool? ModelReached { get; set; }

    public string Answer { get; set; } = string.Empty;

    public bool? AnswerRefused { get; set; }

    public List<string> Citations { get; set; } = [];

    public bool? CitationHit { get; set; }

    public bool NoUnsupportedNumbers { get; set; }

    public List<string> UnsupportedNumbers { get; set; } = [];

    public List<string> MissingMentions { get; set; } = [];

    public List<string> ViolatedClaims { get; set; } = [];

    public bool? Grounded { get; set; }

    public bool? RefusalCorrect { get; set; }

    public long LatencySearchMs { get; set; }

    public long LatencyChatMs { get; set; }

    public List<string> Problems { get; set; } = [];
}
