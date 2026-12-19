using EquipFlow.Application.Search.Services;

namespace EquipFlow.Application.Tests.Search;

public sealed class ContentTermExtractorTests
{
    [Fact]
    public void Extract_KeepsTheContentWordsOfAnOffDomainQuestion()
    {
        var terms = ContentTermExtractor.Extract("How to bake a cake?");

        Assert.Equal(new[] { "bake", "cake" }, terms);
    }

    [Fact]
    public void Extract_KeepsEquipmentTagsAndDomainWords()
    {
        var terms = ContentTermExtractor.Extract(
            "What is the casing bolt torque on the K-501 compressor?");

        Assert.Contains("casing", terms);
        Assert.Contains("torque", terms);
        Assert.Contains("501", terms);
        Assert.Contains("compressor", terms);
    }

    [Fact]
    public void Extract_DropsShortWordsFunctionWordsAndDuplicates()
    {
        var terms = ContentTermExtractor.Extract("What is the the torque, torque for it?");

        Assert.Equal(new[] { "torque" }, terms);
    }

    [Fact]
    public void Extract_StopsAtTheTermCap()
    {
        var terms = ContentTermExtractor.Extract(
            "alpha bravo charlie delta echo foxtrot golf hotel india juliet kilo lima");

        Assert.Equal(ContentTermExtractor.MaxTerms, terms.Count);
        Assert.Equal("alpha", terms[0]);
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("is it ok?")]
    public void Extract_ReturnsNothingWhenThereIsNoContentWord(string? text)
    {
        Assert.Empty(ContentTermExtractor.Extract(text));
    }
}
