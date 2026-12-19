using System.Text.RegularExpressions;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Pulls the content words out of a question so the pipeline can ask the corpus whether it has
/// anything to do with the question at all, before retrieval runs.
/// </summary>
/// <remarks>
/// This is a vocabulary check, not a relevance check. It answers one question: does the plant
/// documentation use any of these words anywhere? That is the question a fused relevance score
/// cannot answer, because a passage found by a single retriever scores 0.5 whatever its similarity
/// is, so an unrelated question and a well matched one arrive at the threshold looking identical.
///
/// The words are matched with the same Postgres 'english' configuration the keyword retriever
/// uses, so stemming and stopword removal happen once, on the same list, on both sides of the
/// comparison. Function words are also dropped here, but only so a refusal can name the words it
/// actually checked instead of listing "how" and "the".
/// </remarks>
public static class ContentTermExtractor
{
    /// <summary>
    /// How many distinct words the corpus is asked about. The first few content words carry the
    /// subject of a question, and the cap keeps the check to a bounded number of lookups.
    /// </summary>
    public const int MaxTerms = 8;

    private const int MinimumLength = 3;

    private static readonly Regex WordPattern = new(
        @"[A-Za-z0-9]+",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    private static readonly HashSet<string> FunctionWords = new(StringComparer.Ordinal)
    {
        "about", "after", "again", "against", "all", "also", "and", "any", "are", "because", "been",
        "before", "being", "between", "both", "but", "can", "could", "did", "does", "doing", "down",
        "each", "for", "from", "further", "had", "has", "have", "having", "her", "here", "hers", "him",
        "his", "how", "into", "its", "just", "may", "might", "more", "most", "not", "now", "off", "once",
        "only", "other", "our", "ours", "out", "over", "own", "same", "shall", "she", "should", "some",
        "such", "than", "that", "the", "their", "theirs", "them", "then", "there", "these", "they",
        "this", "those", "through", "too", "under", "until", "very", "was", "were", "what", "when",
        "where", "which", "while", "who", "whom", "why", "will", "with", "would", "you", "your", "yours"
    };

    /// <summary>
    /// Returns up to <see cref="MaxTerms"/> distinct content words from <paramref name="text"/>,
    /// lower-cased and in the order they appear.
    /// </summary>
    public static IReadOnlyList<string> Extract(string? text, int maxTerms = MaxTerms)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var terms = new List<string>();
        var seen = new HashSet<string>(StringComparer.Ordinal);

        foreach (Match match in WordPattern.Matches(text))
        {
            var word = match.Value.ToLowerInvariant();
            if (word.Length < MinimumLength || FunctionWords.Contains(word))
            {
                continue;
            }

            if (seen.Add(word))
            {
                terms.Add(word);
            }

            if (terms.Count >= maxTerms)
            {
                break;
            }
        }

        return terms;
    }
}
