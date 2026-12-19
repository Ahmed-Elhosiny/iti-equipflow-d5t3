using EquipFlow.Application.Search.Services;

namespace EquipFlow.Application.Tests.Search;

public sealed class DocumentCodeExtractorTests
{
    [Fact]
    public void Extract_FindsAProcedureCodeInASentence()
    {
        var codes = DocumentCodeExtractor.Extract(
            "What steps and PPE does LOTO-001 require before I open a pump?");

        Assert.Equal(new[] { "LOTO-001" }, codes);
    }

    [Theory]
    [InlineData("what does PM-100 say about the 8000 hour overhaul", "PM-100")]
    [InlineData("MR-2026-014 root cause", "MR-2026-014")]
    [InlineData("mcc 3b breaker schedule", "MCC 3B")]
    [InlineData("K-501 compressor torque", "K-501")]
    public void Extract_FindsTheCodeShapesTheCorpusUses(string question, string expected)
    {
        Assert.Contains(expected, DocumentCodeExtractor.Extract(question));
    }

    [Fact]
    public void Extract_IgnoresTextWithoutACode()
    {
        Assert.Empty(DocumentCodeExtractor.Extract("how to bake a cake"));
    }

    [Fact]
    public void Extract_DeduplicatesAndKeepsOrder()
    {
        var codes = DocumentCodeExtractor.Extract("LOTO-001 versus PM-100 and loto-001 again");

        Assert.Equal(new[] { "LOTO-001", "PM-100" }, codes);
    }

    [Fact]
    public void Extract_DoesNotReadMeasurementsAsCodes()
    {
        Assert.Empty(DocumentCodeExtractor.Extract("1/2 inch and 3 4 mm"));
    }
}
