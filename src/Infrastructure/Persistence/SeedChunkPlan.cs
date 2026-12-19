using EquipFlow.Application.Features.Documents.Chunking;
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
///
/// A seed file has no pages of its own, so its page numbers are the section sequence: a new page
/// starts where a new section starts. That is the seed corpus's convention and it is measured, so it
/// stays here rather than moving into the shared plan. The budget, the section rule and the
/// title-page rule come from <see cref="DocumentChunkPlan"/>, which the upload path uses too.
/// </remarks>
public static class SeedChunkPlan
{
    /// <summary>
    /// The chunk budget used for the seeded corpus: large enough that one markdown section is one
    /// chunk. See <see cref="DocumentChunkPlan.SectionChunkSize"/>.
    /// </summary>
    public const int SectionChunkSize = DocumentChunkPlan.SectionChunkSize;

    /// <summary>The overlap used when a seeded section does not fit in one chunk.</summary>
    public const int SectionOverlap = DocumentChunkPlan.SectionOverlap;

    /// <summary>
    /// Chunks a seed document at section granularity and drops the title page.
    /// </summary>
    /// <param name="chunker">The chunker that splits text into sections.</param>
    /// <param name="body">The seed document's body.</param>
    /// <param name="documentTitle">The seed document's title.</param>
    /// <returns>The chunks to store, with the page each one is cited as.</returns>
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

    /// <summary>
    /// Applies the seed corpus's page numbering to already-chunked text.
    /// </summary>
    /// <param name="chunks">The chunks, in document order.</param>
    /// <param name="documentTitle">The seed document's title.</param>
    /// <returns>The chunks to store, with the page each one is cited as.</returns>
    public static IReadOnlyList<PlannedChunk> Build(
        IReadOnlyList<ChunkResult> chunks,
        string documentTitle)
    {
        ArgumentNullException.ThrowIfNull(chunks);

        var planned = new List<PlannedChunk>(chunks.Count);
        var pageNumber = 1;
        string? previousSection = null;

        foreach (var chunk in chunks)
        {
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

            planned.Add(new PlannedChunk(chunk, pageNumber, DocumentChunkPlan.TokenCount(chunk.Text)));
        }

        return planned;
    }

    /// <summary>
    /// The front-matter block is the one whose section is the document's own title.
    /// </summary>
    /// <param name="chunk">The chunk to test.</param>
    /// <param name="documentTitle">The seed document's title.</param>
    /// <returns>True when the chunk belongs to the title page.</returns>
    public static bool IsFrontMatter(ChunkResult chunk, string documentTitle) =>
        DocumentChunkPlan.IsFrontMatter(chunk, documentTitle);
}
