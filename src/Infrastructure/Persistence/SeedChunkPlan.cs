using EquipFlow.Application.Ports;

namespace EquipFlow.Infrastructure.Persistence;

/// <summary>
/// Decides which of a seeded document's chunks are stored, and which page each one is cited as.
/// </summary>
/// <remarks>
/// The first block of every seed document is its front matter: the document title, the procedure
/// code with its revision, the scope line and the synthetic-sample disclaimer. It holds no answer,
/// and because it repeats the document's own name it wins lexical matches it should not: it was the
/// best-matching chunk for "How do I replace the mechanical seal on P-101?" in the whole corpus, so
/// the model was handed the disclaimer instead of the procedure. It is not stored.
///
/// Page numbers are computed before the front matter is dropped, because the title page still
/// exists as page 1 and every citation already in the corpus and in the evaluation set counts from
/// it. Dropping the chunk must not renumber the pages behind it.
/// </remarks>
public static class SeedChunkPlan
{
    /// <summary>
    /// The chunk budget used for the seeded corpus: large enough that one markdown section is one
    /// chunk. The 30 seed documents hold 263 sections between them, with a median of 877 characters,
    /// a 95th percentile of 1365 and a longest of 2023, so every section fits whole. That makes the
    /// retrieval unit the answer unit: the six-step lockout sequence comes back as a sequence rather
    /// than as three fragments, and the PPE paragraph comes back with the steps instead of
    /// competing with them for one of three slots.
    /// </summary>
    public const int SectionChunkSize = 2100;

    public const int SectionOverlap = 100;

    /// <summary>
    /// Chunks a seed document at section granularity and drops the title page.
    /// </summary>
    public static IReadOnlyList<PlannedChunk> Plan(
        ITextChunker chunker,
        string body,
        string documentTitle)
    {
        ArgumentNullException.ThrowIfNull(chunker);

        return Build(
            chunker.ChunkText(body, SectionChunkSize, SectionOverlap),
            documentTitle);
    }

    public static IReadOnlyList<PlannedChunk> Build(
        IReadOnlyList<ChunkResult> chunks,
        string documentTitle)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        var planned = new List<PlannedChunk>(chunks.Count);
        var pageNumber = 1;
        string? previousSection = null;

        for (var index = 0; index < chunks.Count; index++)
        {
            var chunk = chunks[index];
            var section = chunk.Section ?? "General";

            if (previousSection is not null
                && !string.Equals(section, previousSection, StringComparison.Ordinal))
            {
                pageNumber++;
            }

            previousSection = section;

            // Every chunk whose section is the document's own title belongs to the title page. The
            // chunker can emit more than one for that block (a full one and an overlap tail), so
            // the rule is on the section rather than on the index.
            if (IsFrontMatter(chunk, documentTitle))
            {
                continue;
            }

            planned.Add(new PlannedChunk(chunk, pageNumber));
        }

        return planned;
    }

    /// <summary>
    /// The front-matter block is the one whose section is the document's own title.
    /// </summary>
    public static bool IsFrontMatter(ChunkResult chunk, string documentTitle) =>
        !string.IsNullOrWhiteSpace(chunk.Section)
        && string.Equals(chunk.Section.Trim(), documentTitle.Trim(), StringComparison.OrdinalIgnoreCase);
}

/// <summary>
/// A chunk that will be stored, with the page it is cited as.
/// </summary>
public sealed record PlannedChunk(ChunkResult Chunk, int PageNumber);
