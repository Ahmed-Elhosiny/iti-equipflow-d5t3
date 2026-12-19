using EquipFlow.Application.Ports;

namespace EquipFlow.Application.Features.Documents.Chunking;

/// <summary>
/// One chunk that will be stored, with the page it is cited as and the token count recorded for it.
/// </summary>
/// <param name="Chunk">The chunk text and the section it belongs to.</param>
/// <param name="PageNumber">The page the chunk starts on, or null when the file has no page numbers.</param>
/// <param name="TokenCount">The word count stored with the chunk.</param>
public sealed record PlannedChunk(ChunkResult Chunk, int? PageNumber, int TokenCount);

/// <summary>
/// Chunks an ingested document the way the seeded corpus is chunked.
/// </summary>
/// <remarks>
/// There used to be two chunkers in practice: the seeder used one section per chunk at a 2,100
/// character budget, and the manager upload used the chunker's 500-character default over text
/// whose line breaks had already been flattened away, so an uploaded document had no sections at
/// all. Both paths now come through here, so the budget, the section rule and the title-page rule
/// cannot drift apart again.
///
/// Page numbers come from the file when the extractor could read them. A section that runs across
/// a page break stays one chunk and is cited as the page it starts on, which is what a technician
/// turning to the citation will find the procedure on.
/// </remarks>
public static class DocumentChunkPlan
{
    /// <summary>
    /// The chunk budget: large enough that one markdown section is one chunk. The 30 seed documents
    /// hold 263 sections between them, with a median of 877 characters, a 95th percentile of 1365
    /// and a longest of 2023, so every section fits whole.
    /// </summary>
    public const int SectionChunkSize = 2100;

    /// <summary>The overlap between chunks when a section does not fit in one.</summary>
    public const int SectionOverlap = 100;

    /// <summary>
    /// Chunks an extracted document at section granularity.
    /// </summary>
    /// <param name="chunker">The chunker that splits text into sections.</param>
    /// <param name="document">The extracted document, with its pages.</param>
    /// <param name="documentTitle">The title the title page is recognised by.</param>
    /// <param name="dropTitlePage">
    /// Whether a block whose section is the document's own title is left out. It holds no answer and
    /// repeats the document's name, so it wins lexical matches it cannot satisfy.
    /// </param>
    /// <returns>The chunks to store, in document order.</returns>
    public static IReadOnlyList<PlannedChunk> Plan(
        ITextChunker chunker,
        ExtractedDocument document,
        string documentTitle,
        bool dropTitlePage = true)
    {
        ArgumentNullException.ThrowIfNull(chunker);
        ArgumentNullException.ThrowIfNull(document);

        var chunks = chunker.ChunkText(document.Text, SectionChunkSize, SectionOverlap);
        return Assign(document, chunks, documentTitle, dropTitlePage);
    }

    /// <summary>
    /// Assigns each chunk its section, page and token count.
    /// </summary>
    /// <param name="document">The extracted document the chunks came from.</param>
    /// <param name="chunks">The chunks, in document order.</param>
    /// <param name="documentTitle">The title the title page is recognised by.</param>
    /// <param name="dropTitlePage">Whether to leave out the title page.</param>
    /// <returns>The chunks to store, in document order.</returns>
    public static IReadOnlyList<PlannedChunk> Assign(
        ExtractedDocument document,
        IReadOnlyList<ChunkResult> chunks,
        string documentTitle,
        bool dropTitlePage = true)
    {
        ArgumentNullException.ThrowIfNull(document);
        ArgumentNullException.ThrowIfNull(chunks);

        var planned = new List<PlannedChunk>(chunks.Count);
        var cursor = 0;

        foreach (var chunk in chunks)
        {
            if (dropTitlePage && IsFrontMatter(chunk, documentTitle))
            {
                continue;
            }

            var offset = FindStart(document.Text, chunk, ref cursor);
            planned.Add(new PlannedChunk(chunk, document.PageNumberAt(offset), TokenCount(chunk.Text)));
        }

        return planned;
    }

    /// <summary>
    /// Whether a chunk is the document's own title page.
    /// </summary>
    /// <remarks>
    /// A markdown document names its title page with a heading, so the section says what it is. An
    /// extracted document has no heading there: its title page is the block before the first
    /// section, with no section and the document's own title as its first line.
    /// </remarks>
    /// <param name="chunk">The chunk to test.</param>
    /// <param name="documentTitle">The document's title.</param>
    /// <returns>True when the chunk belongs to the title page.</returns>
    public static bool IsFrontMatter(ChunkResult chunk, string documentTitle)
    {
        if (string.IsNullOrWhiteSpace(documentTitle))
        {
            return false;
        }

        var title = documentTitle.Trim();

        if (!string.IsNullOrWhiteSpace(chunk.Section))
        {
            return string.Equals(chunk.Section.Trim(), title, StringComparison.OrdinalIgnoreCase);
        }

        return string.Equals(FirstLine(chunk.Text), title, StringComparison.OrdinalIgnoreCase);
    }

    private static string FirstLine(string text)
    {
        var newline = text.IndexOf('\n', StringComparison.Ordinal);
        return (newline < 0 ? text : text[..newline]).Trim();
    }

    /// <summary>
    /// The word count stored with a chunk. Both ingestion paths use this one, so a chunk's recorded
    /// size does not depend on which path produced it.
    /// </summary>
    /// <param name="text">The chunk text.</param>
    /// <returns>The number of words in it.</returns>
    public static int TokenCount(string text) =>
        text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length;

    /// <summary>
    /// Where a chunk starts in the document text, so its page can be read off the offset.
    /// </summary>
    /// <remarks>
    /// The chunker returns text, not offsets, and the chunk carries a "[Section: ...]" prefix, so
    /// the body is looked for from the previous chunk's start. The cursor only moves forward, which
    /// keeps a repeated sentence from pulling a chunk back to an earlier page.
    /// </remarks>
    private static int FindStart(string text, ChunkResult chunk, ref int cursor)
    {
        if (cursor > text.Length)
        {
            cursor = text.Length;
        }

        var body = chunk.Text;
        const string PrefixMarker = "]\n";
        if (body.StartsWith("[Section: ", StringComparison.Ordinal))
        {
            var prefixEnd = body.IndexOf(PrefixMarker, StringComparison.Ordinal);
            if (prefixEnd > 0)
            {
                body = body[(prefixEnd + PrefixMarker.Length)..];
            }
        }

        var probe = body.Length > 80 ? body[..80] : body;
        if (probe.Length == 0)
        {
            return cursor;
        }

        var found = text.IndexOf(probe, cursor, StringComparison.Ordinal);
        if (found < 0)
        {
            // The chunk is not a verbatim slice (it was trimmed at both ends); keeping the previous
            // page is better than inventing one.
            return cursor;
        }

        cursor = found;
        return found;
    }
}
