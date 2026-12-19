using System.Text;
using System.Text.RegularExpressions;
using EquipFlow.Application.Ports;

namespace EquipFlow.Infrastructure.Text;

public sealed partial class StructureAwareTextChunker : ITextChunker
{
    /// <summary>
    /// The most words a line may hold and still count as a heading. A procedure step is a sentence
    /// and runs longer than this, which is what keeps "1. Isolate and lock out the pump." in the
    /// body where it belongs.
    /// </summary>
    private const int MaxHeadingWords = 6;

    // Regex to match Markdown headers: # Header 1, ## Header 2, etc.
    [GeneratedRegex(@"^(#{1,6})\s+(.+)$", RegexOptions.Multiline)]
    private static partial Regex HeaderRegex();

    /// <summary>
    /// A numbered heading in text extracted from a PDF or DOCX, where headings are plain lines such
    /// as "4. Removal" or "2.3 Tools". The number must be followed by a dot or a closing bracket,
    /// and the line must not run on into a sentence, so a numbered step is not mistaken for a
    /// heading and stripped out of its own paragraph.
    /// </summary>
    [GeneratedRegex(@"^(\d+(?:\.\d+)*)[.)]\s+([A-Z][^.!?]{1,44})$")]
    private static partial Regex NumberedHeadingRegex();

    public IReadOnlyList<ChunkResult> ChunkText(
        string text,
        int maxChunkSize = 500,
        int overlap = 50)
    {
        ArgumentNullException.ThrowIfNull(text);

        if (maxChunkSize <= 0) throw new ArgumentOutOfRangeException(nameof(maxChunkSize));
        if (overlap < 0 || overlap >= maxChunkSize) throw new ArgumentOutOfRangeException(nameof(overlap));
        if (text.Length == 0) return [];

        var chunks = new List<ChunkResult>();
        var blocks = HeaderRegex().IsMatch(text)
            ? SplitByMarkdownHeaders(text)
            : SplitByNumberedHeadings(text);

        foreach (var block in blocks)
        {
            var blockChunks = ChunkSingleBlock(block.Text, block.Section, maxChunkSize, overlap);
            chunks.AddRange(blockChunks);
        }

        return chunks;
    }

    private static List<(string Text, string? Section)> SplitByMarkdownHeaders(string text)
    {
        var blocks = new List<(string Text, string? Section)>();
        var lines = text.Split('\n');
        
        var currentSection = (string?)null;
        var currentText = new StringBuilder();

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd('\r');
            var match = HeaderRegex().Match(line);
            
            if (match.Success)
            {
                if (currentText.Length > 0)
                {
                    blocks.Add((currentText.ToString().Trim(), currentSection));
                    currentText.Clear();
                }
                currentSection = match.Groups[2].Value.Trim();
            }
            else
            {
                currentText.AppendLine(line);
            }
        }

        if (currentText.Length > 0)
        {
            blocks.Add((currentText.ToString().Trim(), currentSection));
        }

        return blocks;
    }

    /// <summary>
    /// Splits extracted text on numbered headings.
    /// </summary>
    /// <remarks>
    /// Extracted text has no markdown, so a heading is a numbered line on its own. The heading line
    /// becomes the section and leaves the body, exactly as a markdown heading does, so a chunk's
    /// text reads the same whichever format it came from.
    /// </remarks>
    private static List<(string Text, string? Section)> SplitByNumberedHeadings(string text)
    {
        var blocks = new List<(string Text, string? Section)>();
        var lines = text.Split('\n');

        var currentSection = (string?)null;
        var currentText = new StringBuilder();

        foreach (var rawLine in lines)
        {
            var line = rawLine.TrimEnd('\r');
            var heading = MatchNumberedHeading(line);

            if (heading is not null)
            {
                if (currentText.Length > 0)
                {
                    blocks.Add((currentText.ToString().Trim(), currentSection));
                    currentText.Clear();
                }

                currentSection = heading;
            }
            else
            {
                currentText.AppendLine(line);
            }
        }

        if (currentText.Length > 0)
        {
            blocks.Add((currentText.ToString().Trim(), currentSection));
        }

        return blocks;
    }

    private static string? MatchNumberedHeading(string line)
    {
        var trimmed = line.Trim();
        if (trimmed.Length == 0)
        {
            return null;
        }

        var match = NumberedHeadingRegex().Match(trimmed);
        if (!match.Success)
        {
            return null;
        }

        var title = match.Groups[2].Value.Trim();
        if (title.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length > MaxHeadingWords)
        {
            return null;
        }

        // The section keeps its number, the way a markdown heading does ("## 4. Removal" is
        // "4. Removal"), so a citation reads the same whichever format the document came from.
        return match.Value.Trim();
    }

    private static List<ChunkResult> ChunkSingleBlock(string text, string? section, int maxChunkSize, int overlap)
    {
        var chunks = new List<ChunkResult>();
        if (string.IsNullOrWhiteSpace(text)) return chunks;

        var start = 0;
        var previousEnd = -1;

        // Context prefix for the chunk based on section
        var contextPrefix = string.IsNullOrEmpty(section) ? "" : $"[Section: {section}]\n";

        // A block that fits is one chunk. Without this the loop below splits it anyway when the
        // block ends with anything after its last sentence terminator: it emits the text up to the
        // terminator and then a second chunk holding the overlap tail, so a short section became a
        // fragment plus a 50-character duplicate of its own ending.
        if (text.Length <= maxChunkSize)
        {
            return [new ChunkResult(contextPrefix + text.Trim(), section)];
        }

        while (start < text.Length)
        {
            var limit = Math.Min(start + maxChunkSize, text.Length);
            var end = FindLastSentenceBoundary(text, start, limit, previousEnd);

            if (end == -1)
            {
                end = HasSentenceBoundaryAfter(text, limit) ? limit : FindLastWordBoundary(text, start, limit, previousEnd);
            }

            if (end <= start || end <= previousEnd)
            {
                end = limit;
            }

            var chunkText = text[start..end].Trim();
            if (!string.IsNullOrWhiteSpace(chunkText))
            {
                chunks.Add(new ChunkResult(contextPrefix + chunkText, section));
            }

            if (end == text.Length) break;

            previousEnd = end;
            start = end - overlap;
            if (start < 0) start = 0;
        }

        return chunks;
    }

    private static int FindLastSentenceBoundary(string text, int start, int limit, int previousEnd)
    {
        for (var index = limit - 1; index >= start; index--)
        {
            if (index + 1 > previousEnd && IsSentenceTerminator(text[index]))
                return index + 1;
        }
        return -1;
    }

    private static bool HasSentenceBoundaryAfter(string text, int limit)
    {
        for (var index = limit; index < text.Length; index++)
        {
            if (IsSentenceTerminator(text[index])) return true;
        }
        return false;
    }

    private static int FindLastWordBoundary(string text, int start, int limit, int previousEnd)
    {
        for (var index = limit - 1; index > start; index--)
        {
            if (index + 1 > previousEnd && char.IsWhiteSpace(text[index]))
                return index + 1;
        }
        return limit;
    }

    private static bool IsSentenceTerminator(char character) => character is '.' or '!' or '?';
}
