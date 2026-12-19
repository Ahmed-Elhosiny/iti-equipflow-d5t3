using EquipFlow.Application.Features.Documents.Chunking;
using EquipFlow.Application.Ports;
using EquipFlow.Infrastructure.Persistence;
using EquipFlow.Infrastructure.Text;

namespace EquipFlow.Infrastructure.Tests.Persistence;

/// <summary>
/// The upload path and the seed path must chunk the same document the same way; they used to run at
/// two different budgets over two different texts.
/// </summary>
public sealed class DocumentChunkPlanTests
{
    private const string Title = "P-101 Mechanical Seal Replacement Procedure";

    private const string Body =
        """
        ## P-101 Mechanical Seal Replacement Procedure
        Procedure SOP-SEAL-01, revision 1.6.

        ## 1. Scope
        This procedure covers the single mechanical seal.

        ## 4. Removal
        Isolate and lock out, then remove the gland.

        ## 6. Installation
        Tighten the M10 nuts in a cross pattern to 45 Nm.
        """;

    [Fact]
    public void Plan_ProducesTheSameSectionsAndTextAsTheSeedPlan()
    {
        var chunker = new StructureAwareTextChunker();

        var seeded = SeedChunkPlan.Plan(chunker, Body, Title);
        var uploaded = DocumentChunkPlan.Plan(chunker, ExtractedDocument.FromText(Body), Title);

        Assert.Equal(seeded.Count, uploaded.Count);
        Assert.Equal(
            seeded.Select(entry => entry.Chunk.Section),
            uploaded.Select(entry => entry.Chunk.Section));
        Assert.Equal(
            seeded.Select(entry => entry.Chunk.Text),
            uploaded.Select(entry => entry.Chunk.Text));
        Assert.Equal(
            seeded.Select(entry => entry.TokenCount),
            uploaded.Select(entry => entry.TokenCount));
        // A format with no page numbers cites no page rather than a page nobody supplied.
        Assert.All(uploaded, entry => Assert.Null(entry.PageNumber));
    }

    [Fact]
    public void Plan_AssignsEachChunkThePageItStartsOn()
    {
        var chunker = new StructureAwareTextChunker();

        var document = new ExtractedDocument(
        [
            new ExtractedPage(1, """
                P-101 Mechanical Seal Replacement Procedure
                SOP-SEAL-01, revision 1.6.

                1. Scope
                This procedure covers the single mechanical seal.
                """),
            new ExtractedPage(2, """
                2. Tools and Equipment
                A torque wrench and a 32.0 mm setting fixture.

                3. Setting the Dimension
                Set the seal to the 32.0 mm dimension.
                """)
        ]);

        var planned = DocumentChunkPlan.Plan(chunker, document, Title);

        // Page 1 holds the title page and Scope; page 2 holds the two sections after it.
        Assert.Equal(["1. Scope", "2. Tools and Equipment", "3. Setting the Dimension"],
            planned.Select(entry => entry.Chunk.Section));
        Assert.Equal([1, 2, 2], planned.Select(entry => entry.PageNumber));
    }

    [Fact]
    public void Plan_KeepsASectionThatRunsAcrossAPageBreakWholeAndCitesThePageItStartsOn()
    {
        var chunker = new StructureAwareTextChunker();

        var document = new ExtractedDocument(
        [
            new ExtractedPage(1, """
                4. Removal
                Isolate and lock out, close the suction and discharge valves, drain the casing and
                """),
            new ExtractedPage(2, """
                disconnect the seal flush line. Remove the coupling guard and element, mark the gland
                and bearing bracket, and withdraw the gland and stationary seat.
                """)
        ]);

        var planned = DocumentChunkPlan.Plan(chunker, document, Title);

        var chunk = Assert.Single(planned);
        Assert.Equal("4. Removal", chunk.Chunk.Section);
        Assert.Contains("withdraw the gland and stationary seat", chunk.Chunk.Text);
        Assert.Equal(1, chunk.PageNumber);
    }

    [Fact]
    public void Plan_DropsATitlePageWhoseSectionIsTheDocumentsOwnTitle()
    {
        var chunker = new StructureAwareTextChunker();

        var document = ExtractedDocument.FromText(
            """
            ## P-101 Mechanical Seal Replacement Procedure
            Procedure SOP-SEAL-01, revision 1.6. Synthetic sample document.

            ## 1. Scope
            This procedure covers the single mechanical seal.
            """);

        var planned = DocumentChunkPlan.Plan(chunker, document, Title);

        var chunk = Assert.Single(planned);
        Assert.Equal("1. Scope", chunk.Chunk.Section);
        Assert.DoesNotContain("Synthetic sample document", chunk.Chunk.Text);
    }
          }
