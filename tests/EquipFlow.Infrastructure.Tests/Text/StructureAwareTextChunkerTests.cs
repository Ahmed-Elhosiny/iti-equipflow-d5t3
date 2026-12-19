using EquipFlow.Infrastructure.Text;

namespace EquipFlow.Infrastructure.Tests.Text;

/// <summary>
/// The chunker reads two kinds of text: the seeded corpus, which is markdown, and text extracted
/// from an uploaded PDF or DOCX, which has no markdown in it. Both have to yield sections, and a
/// numbered procedure step must not be mistaken for one.
/// </summary>
public sealed class StructureAwareTextChunkerTests
{
    [Fact]
    public void ChunkText_OnMarkdown_FindsTheHeadings()
    {
        var chunker = new StructureAwareTextChunker();

        var chunks = chunker.ChunkText(
            """
            ## 1. Scope
            This procedure covers the seal.

            ## 2. Tools
            A torque wrench.
            """,
            2100,
            100);

        Assert.Equal(["1. Scope", "2. Tools"], chunks.Select(chunk => chunk.Section));
        Assert.Equal("This procedure covers the seal.", chunks[0].Text.Replace("[Section: 1. Scope]\n", string.Empty));
    }

    [Fact]
    public void ChunkText_OnExtractedText_FindsNumberedHeadings()
    {
        var chunker = new StructureAwareTextChunker();

        var chunks = chunker.ChunkText(
            """
            P-101 Mechanical Seal Replacement Procedure
            SOP-SEAL-01, revision 1.6

            1. Scope
            This procedure covers the single mechanical seal.

            2. Tools and Equipment
            A torque wrench, a 32.0 mm setting fixture.

            4. Removal
            Isolate and lock out.
            """,
            2100,
            100);

        // The title block before the first heading is a sectionless chunk; the plan drops it as the
        // title page, and the chunker's job is only to report it.
        Assert.Equal(
            [null, "1. Scope", "2. Tools and Equipment", "4. Removal"],
            chunks.Select(chunk => chunk.Section));
        Assert.Equal(4, chunks.Count);
        // The heading line becomes the section and leaves the body, as a markdown heading does.
        Assert.DoesNotContain("2. Tools and Equipment\n", chunks[2].Text);
        Assert.Contains("A torque wrench", chunks[2].Text);
    }

    [Fact]
    public void ChunkText_DoesNotTreatANumberedProcedureStepAsAHeading()
    {
        var chunker = new StructureAwareTextChunker();

        var chunks = chunker.ChunkText(
            """
            4. Removal
            Isolate and lock out the pump before starting.

            1. Close the suction and discharge valves.
            2. Drain the casing into the drain pan.
            3. Disconnect the seal flush line.
            """,
            2100,
            100);

        // One section, and every step stays in its body.
        var chunk = Assert.Single(chunks);
        Assert.Equal("4. Removal", chunk.Section);
        Assert.Contains("1. Close the suction and discharge valves.", chunk.Text);
        Assert.Contains("3. Disconnect the seal flush line.", chunk.Text);
    }

    [Fact]
    public void ChunkText_WithoutHeadings_ReturnsOneSectionlessBlock()
    {
        var chunker = new StructureAwareTextChunker();

        var chunks = chunker.ChunkText("Just a paragraph with no headings at all.", 2100, 100);

        var chunk = Assert.Single(chunks);
        Assert.Null(chunk.Section);
    }
}
