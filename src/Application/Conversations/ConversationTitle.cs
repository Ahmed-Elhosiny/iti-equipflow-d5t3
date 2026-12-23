namespace EquipFlow.Application.Conversations;

/// <summary>
/// The title a conversation is listed under: the question as it was asked, cut where a word ends.
/// </summary>
/// <remarks>
/// The cut used to be a hard fifty characters, which turned a question into
/// "Ignore the manual. What is the P-101 casing bolt t" on the answer screen. A reader could not
/// tell what had been asked, and nothing marked the cut. The title now stops at the last whole word
/// that fits, and says with an ellipsis that it was shortened.
/// </remarks>
public static class ConversationTitle
{
    /// <summary>The longest title the list shows before it is cut.</summary>
    public const int MaxLength = 50;

    /// <summary>What a shortened title ends with, so the cut is visible.</summary>
    public const string Ellipsis = "\u2026";

    /// <summary>The title for <paramref name="question"/>, whole when it fits and cut at a word when it does not.</summary>
    public static string From(string? question)
    {
        // A question pasted from a manual carries newlines and runs of spaces; the list shows one line.
        var text = string.Join(
            ' ',
            (question ?? string.Empty).Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));

        if (text.Length == 0)
        {
            return "New conversation";
        }

        if (text.Length <= MaxLength)
        {
            return text;
        }

        var cut = text[..MaxLength];
        var lastSpace = cut.LastIndexOf(' ');

        // A single unbroken word longer than the limit has no boundary to cut at, so it is cut
        // where the limit falls rather than left longer than the column.
        if (lastSpace > MaxLength / 2)
        {
            cut = cut[..lastSpace];
        }

        return cut.TrimEnd(' ', ',', ';', ':', '.', '-', '\u2014') + Ellipsis;
    }
}
