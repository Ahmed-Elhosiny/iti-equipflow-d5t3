using System.Text.RegularExpressions;

namespace EquipFlow.Application.Search.Services;

/// <summary>
/// Finds the document codes a question names, so the document the reader pointed at can lead the
/// answer instead of competing with every other document on a relevance score.
/// </summary>
/// <remarks>
/// A code is a short prefix, a dash or a space and a number, with an optional second segment:
/// LOTO-001, PM-100, CSE-001, MCC 3B, MR-2026-014. The number is what makes it a code, and after a
/// space it has to be a number: "MCC 3B" is a code, "and 3 mm" is not.
/// This is deliberately a different shape from
/// <see cref="EquipmentTagExtractor"/>, which leaves long prefixes alone because a procedure number
/// is not a machine.
///
/// Matching the shape proves nothing: ISO 10816 and 1/2 inch are not codes. What makes this safe is
/// that every candidate is resolved against the corpus afterwards, and a token that resolves to no
/// document, or to more than one, does nothing at all.
/// </remarks>
public static class DocumentCodeExtractor
{
    private static readonly Regex CodePattern = new(
        @"(?<![A-Za-z0-9])([A-Za-z]{1,5}(?:-\d{1,6}(?:-[A-Za-z0-9]{1,4})?|\s(?:\d{2,4}[A-Za-z]?|\d[A-Za-z])))(?![A-Za-z0-9])",
        RegexOptions.Compiled | RegexOptions.CultureInvariant);

    /// <summary>
    /// Returns the distinct code-shaped tokens in <paramref name="text"/>, upper-cased, in the order
    /// they appear.
    /// </summary>
    public static IReadOnlyList<string> Extract(string? text)
    {
        if (string.IsNullOrWhiteSpace(text))
        {
            return Array.Empty<string>();
        }

        var codes = new List<string>();
        var seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (Match match in CodePattern.Matches(text))
        {
            var code = Regex.Replace(match.Groups[1].Value.Trim(), @"\s+", " ").ToUpperInvariant();
            if (seen.Add(code))
            {
                codes.Add(code);
            }
        }

        return codes;
    }
}
