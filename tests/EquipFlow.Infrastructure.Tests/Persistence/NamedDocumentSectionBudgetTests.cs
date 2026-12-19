using EquipFlow.Infrastructure.Persistence;
using EquipFlow.Infrastructure.Text;

namespace EquipFlow.Infrastructure.Tests.Persistence;

/// <summary>
/// When a document is named, its sections are taken in document order and the number that fit is
/// what the answer budget allows. These tests hold the two cases that exposed the defect to the
/// facts they have to carry: the seal procedure's setting dimension and gland torque, and LOTO-001's
/// PPE line and six-step sequence.
/// </summary>
public sealed class NamedDocumentSectionBudgetTests
{
    /// <summary>The named document may take the result slots minus the two kept for the rest.</summary>
    private const int SectionsTakenForATopKOfEight = 6;

    [Fact]
    public void TheSealProcedureCarriesItsSettingDimensionAndGlandTorqueWithinSixSections()
    {
        var sections = SectionsOf("P-101 Mechanical Seal Replacement Procedure");

        var taken = sections.Take(SectionsTakenForATopKOfEight).Select(section => section.Text).ToList();

        Assert.Contains(taken, text => text.Contains("32.0 mm", StringComparison.Ordinal));
        Assert.Contains(taken, text => text.Contains("45 Nm", StringComparison.Ordinal));
    }

    [Fact]
    public void LotoCarriesItsPpeLineAndSixStepSequenceWithinSixSections()
    {
        var sections = SectionsOf("LOTO-001 Plant Lockout Tagout Procedure");

        var taken = sections.Take(SectionsTakenForATopKOfEight).Select(section => section.Text).ToList();

        Assert.Contains(taken, text => text.Contains("Minimum PPE", StringComparison.Ordinal));
        Assert.Contains(taken, text => text.Contains("The Six-Step LOTO Sequence", StringComparison.Ordinal));
        Assert.Contains(taken, text => text.Contains("Verify zero energy", StringComparison.Ordinal));
    }

    [Fact]
    public void SixSectionsStayInsideTheCharacterBudgetForEverySeedDocument()
    {
        var chunker = new StructureAwareTextChunker();

        var worst = SeedDocumentLoader.Load()
            .Select(document => SeedChunkPlan.Plan(chunker, document.Body, document.Title)
                .Take(SectionsTakenForATopKOfEight)
                .Sum(entry => entry.Chunk.Text.Length))
            .Max();

        Assert.True(
            worst <= 10000,
            $"Six sections of one document came to {worst} characters, over the 10000 budget.");
    }

    private static IReadOnlyList<Application.Ports.ChunkResult> SectionsOf(string title)
    {
        var document = SeedDocumentLoader.Load().Single(entry => entry.Title == title);

        return SeedChunkPlan.Plan(new StructureAwareTextChunker(), document.Body, document.Title)
            .Select(entry => entry.Chunk)
            .ToList();
    }
}
