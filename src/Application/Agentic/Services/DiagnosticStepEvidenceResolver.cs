using System.Text.RegularExpressions;
using EquipFlow.Application.Agentic.Contracts;

namespace EquipFlow.Application.Agentic.Services;

/// <summary>
/// Attaches every diagnostic step to the manual passage it came from.
/// </summary>
/// <remarks>
/// The planner is asked to return a passage id, and a small local model copies identifiers badly:
/// it omits them, reformats them, or invents one it has never seen. An invented id resolves to
/// nothing, which is how a plan full of real manual values ends up rendering with no source behind
/// any step. The passages the plan was written from are known here, so a step is matched to its
/// source by the figures and the distinctive wording it repeats. A step that shares no figure and
/// no wording with any passage keeps a null id: an empty source is honest, a plausible neighbour is
/// not.
/// </remarks>
public static class DiagnosticStepEvidenceResolver
{
    /// <summary>Minimum score for a step to be attached to a passage at all.</summary>
    private const int MinimumScore = 3;

    /// <summary>A shared figure is worth more than a shared word: manual values are distinctive.</summary>
    private const int SharedNumberWeight = 4;

    private static readonly Regex NumberPattern = new(@"\d+(?:[.,]\d+)?", RegexOptions.Compiled);
    private static readonly Regex TermPattern = new(@"[A-Za-z][A-Za-z0-9]{2,}", RegexOptions.Compiled);

    /// <summary>
    /// Words that appear in almost every procedure step and would otherwise match everything.
    /// </summary>
    private static readonly HashSet<string> StopWords = new(StringComparer.Ordinal)
    {
        "the", "and", "for", "with", "from", "that", "this", "these", "those", "are", "was", "were",
        "has", "have", "had", "not", "any", "all", "its", "into", "out", "per", "when", "then",
        "than", "before", "after", "while", "step", "check", "verify", "confirm", "ensure",
        "inspect", "review", "record", "complete", "perform", "should", "must", "may", "can",
        "each", "every", "both", "also", "only", "same", "than", "there", "their"
    };

    public static DiagnosticPlanOutput AttachEvidence(
        DiagnosticPlanOutput plan,
        IReadOnlyList<EvidenceChunk>? evidence)
    {
        if (plan.Steps is null || plan.Steps.Count == 0 || evidence is null || evidence.Count == 0)
        {
            return plan;
        }

        var knownIds = evidence
            .Select(chunk => chunk.ChunkId)
            .ToHashSet();

        var steps = plan.Steps
            .Select(step => step with
            {
                EvidenceChunkId = Resolve(step, knownIds, evidence)
            })
            .ToList();

        return plan with { Steps = steps };
    }

    private static string? Resolve(
        DiagnosticStep step,
        IReadOnlySet<Guid> knownIds,
        IReadOnlyList<EvidenceChunk> evidence)
    {
        // An id the model returned is kept only when it names a passage the planner was actually
        // given. Anything else is treated as invented and resolved from the step's own wording.
        if (Guid.TryParse(step.EvidenceChunkId, out var claimed) && knownIds.Contains(claimed))
        {
            return claimed.ToString();
        }

        var numbers = Numbers(step.Description);
        var terms = Terms(step.Description);
        if (numbers.Count == 0 && terms.Count < MinimumScore)
        {
            return null;
        }

        EvidenceChunk? best = null;
        var bestScore = 0;

        foreach (var chunk in evidence)
        {
            var chunkNumbers = Numbers(chunk.Content);
            var chunkTerms = Terms(chunk.Content);

            var score = numbers.Count(chunkNumbers.Contains) * SharedNumberWeight
                + terms.Count(chunkTerms.Contains);

            if (score > bestScore)
            {
                bestScore = score;
                best = chunk;
            }
        }

        return best is not null && bestScore >= MinimumScore ? best.ChunkId.ToString() : null;
    }

    /// <summary>
    /// Figures worth matching on: decimals and numbers of three digits or more. A bare "1" or "15"
    /// appears in too many passages to identify one.
    /// </summary>
    private static HashSet<string> Numbers(string text)
    {
        var numbers = new HashSet<string>(StringComparer.Ordinal);
        foreach (Match match in NumberPattern.Matches(text))
        {
            var value = match.Value.Replace(',', '.');
            if (value.Contains('.') || value.Length >= 3)
            {
                numbers.Add(value);
            }
        }

        return numbers;
    }

    private static HashSet<string> Terms(string text) =>
        TermPattern.Matches(text)
            .Select(match => match.Value.ToLowerInvariant())
            .Where(term => !StopWords.Contains(term))
            .ToHashSet(StringComparer.Ordinal);
}
