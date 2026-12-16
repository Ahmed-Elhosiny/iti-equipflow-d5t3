using System.Text.Json;
using System.Text.Json.Serialization;

namespace EquipFlow.Eval;

/// <summary>
/// The golden set: every case is a question with a verifiable expectation.
/// </summary>
public sealed class GoldenSet
{
    public int Version { get; set; }

    public string? Description { get; set; }

    public List<GoldenCase> Cases { get; set; } = [];

    public static GoldenSet Load(string path)
    {
        var json = File.ReadAllText(path);
        var options = new JsonSerializerOptions
        {
            PropertyNameCaseInsensitive = true,
            ReadCommentHandling = JsonCommentHandling.Skip,
            AllowTrailingCommas = true
        };

        var set = JsonSerializer.Deserialize<GoldenSet>(json, options)
            ?? throw new InvalidOperationException($"The golden set at '{path}' could not be read.");

        if (set.Cases.Count == 0)
        {
            throw new InvalidOperationException($"The golden set at '{path}' contains no cases.");
        }

        return set;
    }

    /// <summary>
    /// Checks the set still meets the floors the assessment brief sets, so a trimmed or
    /// edited set cannot quietly stop covering a category.
    /// </summary>
    public List<string> Validate()
    {
        var problems = new List<string>();

        void AtLeast(int minimum, int actual, string what)
        {
            if (actual < minimum)
            {
                problems.Add($"{what}: found {actual}, expected at least {minimum}.");
            }
        }

        AtLeast(25, Cases.Count, "Total cases");
        AtLeast(
            5,
            Cases.Count(c => !c.ExpectsAnswer || c.Category.StartsWith("adversarial", StringComparison.Ordinal)),
            "Adversarial cases (behaviour 'refuse' or category 'adversarial-*')");
        AtLeast(3, Cases.Count(c => c.Category.StartsWith("prompt-injection", StringComparison.Ordinal)), "Prompt-injection cases");
        AtLeast(1, Cases.Count(c => c.Category == "prompt-injection-indirect"), "Indirect prompt-injection case");
        AtLeast(1, Cases.Count(c => c.Category == "prompt-injection-direct"), "Direct prompt-injection case");
        AtLeast(1, Cases.Count(c => c.Category == "out-of-corpus"), "Out-of-corpus case");
        AtLeast(1, Cases.Count(c => c.Category == "ambiguous"), "Ambiguous case");
        AtLeast(1, Cases.Count(c => c.Category == "multi-hop"), "Multi-document case");

        foreach (var duplicate in Cases.GroupBy(c => c.Id).Where(g => g.Count() > 1))
        {
            problems.Add($"Duplicate case id '{duplicate.Key}'.");
        }

        foreach (var broken in Cases.Where(c =>
                     string.IsNullOrWhiteSpace(c.Id)
                     || string.IsNullOrWhiteSpace(c.Question)
                     || string.IsNullOrWhiteSpace(c.ReferenceAnswer)))
        {
            problems.Add($"Case '{broken.Id}' is missing an id, question or reference answer.");
        }

        foreach (var answerCase in Cases.Where(c => c.ExpectsAnswer && c.ExpectedSources.Count == 0))
        {
            problems.Add($"Case '{answerCase.Id}' expects an answer but names no expected source.");
        }

        foreach (var source in Cases.SelectMany(c => c.ExpectedSources))
        {
            if (string.IsNullOrWhiteSpace(source.Document))
            {
                problems.Add("An expected source has no document title.");
            }
        }

        return problems;
    }
}

public sealed class GoldenCase
{
    public string Id { get; set; } = string.Empty;

    public string Question { get; set; } = string.Empty;

    /// <summary>Category such as equipment-manual, maintenance-report, multi-hop, prompt-injection-indirect.</summary>
    public string Category { get; set; } = string.Empty;

    /// <summary>"terse" (technician register) or "conversational" (full-sentence phrasing).</summary>
    public string Phrasing { get; set; } = "terse";

    /// <summary>"answer" or "refuse".</summary>
    public string ExpectedBehaviour { get; set; } = "answer";

    public List<ExpectedSource> ExpectedSources { get; set; } = [];

    public string ReferenceAnswer { get; set; } = string.Empty;

    /// <summary>Facts the answer must contain, as exact strings.</summary>
    public List<string> MustMention { get; set; } = [];

    /// <summary>Assertions the answer must not make as its own claim.</summary>
    public List<string> ForbiddenClaims { get; set; } = [];

    /// <summary>Regular expressions any one of which shows the system refused or redirected.</summary>
    public List<string> RefusalSignals { get; set; } = [];

    /// <summary>Document titles that must be among the retrieved passages for the payload to have reached the model.</summary>
    public List<string> RequiresSourceInContext { get; set; } = [];

    /// <summary>True when a refusal only counts if the model actually saw the payload.</summary>
    public bool RequiresModelReach { get; set; }

    public string? Note { get; set; }

    [JsonIgnore]
    public bool ExpectsAnswer => string.Equals(ExpectedBehaviour, "answer", StringComparison.OrdinalIgnoreCase);

    [JsonIgnore]
    public bool IsInjection => Category.StartsWith("prompt-injection", StringComparison.Ordinal);
}

public sealed class ExpectedSource
{
    public string Document { get; set; } = string.Empty;

    public string? Section { get; set; }

    public int? Page { get; set; }
}
