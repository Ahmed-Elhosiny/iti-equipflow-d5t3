using EquipFlow.Infrastructure.Persistence;
using EquipFlow.Infrastructure.Text;

namespace EquipFlow.Infrastructure.Tests.Persistence;

/// <summary>
/// The seeded corpus is what every answer is measured against, so its shape is worth asserting:
/// one section per chunk, no title page, no duplicated overlap tails, and no synthetic-sample
/// disclaimer anywhere in what can be retrieved.
/// </summary>
public sealed class SeedCorpusChunkingTests
{
    [Fact]
    public void EverySeedDocumentIsChunkedOneSectionPerChunkWithoutItsTitlePage()
    {
        var chunker = new StructureAwareTextChunker();
        var corpus = SeedDocumentLoader.Load();

        Assert.Equal(30, corpus.Count);

        foreach (var document in corpus)
        {
            var planned = SeedChunkPlan.Plan(chunker, document.Body, document.Title);

            Assert.NotEmpty(planned);
            Assert.Equal(
                planned.Count,
                planned.Select(entry => entry.Chunk.Section).Distinct(StringComparer.Ordinal).Count());
            Assert.DoesNotContain(
                planned,
                entry => string.Equals(entry.Chunk.Section, document.Title, StringComparison.OrdinalIgnoreCase));
            Assert.DoesNotContain(
                planned,
                entry => entry.Chunk.Text.Contains("Synthetic sample document", StringComparison.OrdinalIgnoreCase));
        }
    }

    [Fact]
    public void TheSeededCorpusIsStillTwoHundredAndSixtyThreeChunks()
    {
        // 263 is the number every published retrieval figure was measured on. The upload path now
        // shares this plan, so this test is the guard that sharing it did not move the seeded corpus.
        var chunker = new StructureAwareTextChunker();

        var total = SeedDocumentLoader.Load()
            .Sum(document => SeedChunkPlan.Plan(chunker, document.Body, document.Title).Count);

        Assert.Equal(263, total);
    }

    [Fact]
    public void EverySeedSectionFitsInsideOneChunk()
    {
        var chunker = new StructureAwareTextChunker();

        var longest = SeedDocumentLoader.Load()
            .SelectMany(document => chunker.ChunkText(
                document.Body,
                SeedChunkPlan.SectionChunkSize,
                SeedChunkPlan.SectionOverlap))
            .Max(chunk => chunk.Text.Length);

        Assert.True(
            longest <= SeedChunkPlan.SectionChunkSize,
            $"A chunk of {longest} characters exceeded the {SeedChunkPlan.SectionChunkSize} budget, so a section was split.");
    }
}
