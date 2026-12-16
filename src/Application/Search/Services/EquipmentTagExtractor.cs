using System.Text.RegularExpressions;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Finds the equipment tags a question names, so the pipeline can check that the machine it is
/// being asked about actually exists in the corpus before it retrieves anything.
/// </summary>
/// <remarks>
/// A plant tag is one to three letters, a dash and a number: P-101, K-501, CV-101, MCC-3B.
/// Longer prefixes (LOTO-001, CSE-001) are procedure numbers, not machines, and are left alone.
/// Multi-part identifiers keep their tail (MR-2026-014) so a maintenance report is not read as
/// an equipment tag.
/// </remarks>
public static class EquipmentTagExtractor
{
    private static readonly Regex TagPattern = new(
        @"(?<![A-Za-z0-9])([A-Za-z]{1,3}-\d{2,4}(?:-[A-Za-z0-9]{1,4})?)(?![A-Za-z0-9])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Returns the distinct tags in <paramref name="text"/>, upper-cased, in the order they appear.
    /// </summary>
    public static IReadOnlyList<string> Extract(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var tags = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in TagPattern.Matches(text))
        {
            var tag = match.Groups[1].Value.ToUpperInvariant();
            if (seen.Add(tag))
            {
                tags.Add(tag);
            }
        }

        return tags;
    }
}
