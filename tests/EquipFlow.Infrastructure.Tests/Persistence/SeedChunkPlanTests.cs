using EquipFlow.Application.Ports;
using EquipFlow.Infrastructure.Persistence;
using EquipFlow.Infrastructure.Text;

namespace EquipFlow.Infrastructure.Tests.Persistence;

public sealed class SeedChunkPlanTests
{
    private const string Title = "P-101 Mechanical Seal Replacement Procedure";

    [Fact]
    public void Build_DropsTheFrontMatterBlockAndKeepsThePageNumbersBehindIt()
    {
        var chunks = new[]
        {
            new ChunkResult("Procedure SOP-SEAL-01, revision 1.6.", Title),
            new ChunkResult("This procedure covers the single mechanical seal.", "1. Scope"),
            new ChunkResult("Isolate and lock out.", "4. Removal")
        };

        var planned = SeedChunkPlan.Build(chunks, Title);

        Assert.Equal(2, planned.Count);
        Assert.Equal("1. Scope", planned[0].Chunk.Section);
        Assert.Equal(2, planned[0].PageNumber);
        Assert.Equal("4. Removal", planned[1].Chunk.Section);
        Assert.Equal(3, planned[1].PageNumber);
    }

    [Fact]
    public void Build_KeepsEveryChunkWhenTheFirstBlockIsNotTheDocumentTitle()
    {
        var chunks = new[]
        {
            new ChunkResult("First section text.", "1. Scope"),
            new ChunkResult("Second section text.", "2. Detail")
        };

        var planned = SeedChunkPlan.Build(chunks, Title);

        Assert.Equal(2, planned.Count);
        Assert.Equal(1, planned[0].PageNumber);
        Assert.Equal(2, planned[1].PageNumber);
    }

    [Fact]
    public void Build_DropsEveryChunkThatBelongsToTheTitlePage()
    {
        // The chunker emits the title block twice for a block that ends after a sentence: the text
        // and a short overlap tail. Both belong to the title page and neither is stored.
        var chunks = new[]
        {
            new ChunkResult("Procedure SOP-SEAL-01, revision 1.6.", Title),
            new ChunkResult("Procedure SOP-SEAL-01, revision 1.6.*", Title),
            new ChunkResult("First section text.", "1. Scope")
        };

        var planned = SeedChunkPlan.Build(chunks, Title);

        var only = Assert.Single(planned);
        Assert.Equal("1. Scope", only.Chunk.Section);
        Assert.Equal(2, only.PageNumber);
    }

    [Fact]
    public void IsFrontMatter_ComparesTheSectionToTheTitleIgnoringCaseAndSpace()
    {
        Assert.True(SeedChunkPlan.IsFrontMatter(
            new ChunkResult("text", "  p-101 mechanical seal replacement procedure "), Title));
        Assert.False(SeedChunkPlan.IsFrontMatter(new ChunkResult("text", "1. Scope"), Title));
        Assert.False(SeedChunkPlan.IsFrontMatter(new ChunkResult("text", null), Title));
    }

    [Fact]
    public void Chunker_PutsTheFrontMatterUnderTheDocumentTitleAndThePlanDropsIt()
    {
        var body = string.Join('\n',
            "# P-101 Mechanical Seal Replacement Procedure",
            "",
            "*Synthetic sample document for a demo project.*",
            "",
            "## 1. Scope",
            "",
            "This procedure covers the single mechanical seal.",
            "",
            "## 2. Required Tools and Parts",
            "",
            "A calibrated torque wrench.");

        var chunks = new StructureAwareTextChunker().ChunkText(body);

        Assert.Equal(Title, chunks[0].Section);
        Assert.Contains(chunks, chunk => chunk.Section == "1. Scope");
        Assert.Contains(chunks, chunk => chunk.Section == "2. Required Tools and Parts");

        var planned = SeedChunkPlan.Build(chunks, Title);

        Assert.Equal(2, planned.Count);
        Assert.Equal("1. Scope", planned[0].Chunk.Section);
        Assert.Equal(2, planned[0].PageNumber);
        Assert.DoesNotContain(planned, entry => entry.Chunk.Text.Contains("Synthetic sample"));
    }
    [Fact]
    public void Chunker_EmitsOneChunkForABlockThatFits()
    {
        // The block ends with a sentence followed by a marker character, which used to make the
        // chunker emit the text up to the terminator and then a second overlap-tail chunk.
        var chunks = new StructureAwareTextChunker().ChunkText("## 1. Scope\n\nDo the thing.*");

        var only = Assert.Single(chunks);
        Assert.Equal("1. Scope", only.Section);
        Assert.EndsWith("Do the thing.*", only.Text);
    }

    [Fact]
    public void Chunker_StillSplitsABlockLargerThanTheBudget()
    {
        var body = "## 1. Long section\n\n" + string.Join(" ", Enumerable.Repeat("A sentence about the pump.", 40));

        var chunks = new StructureAwareTextChunker().ChunkText(body, maxChunkSize: 200, overlap: 20);

        Assert.True(chunks.Count > 1);
        Assert.All(chunks, chunk => Assert.True(chunk.Text.Length <= 200 + "[Section: 1. Long section]\n".Length));
    }
}
