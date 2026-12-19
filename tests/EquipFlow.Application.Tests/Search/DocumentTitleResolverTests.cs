using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using NSubstitute;

namespace EquipFlow.Application.Tests.Search;

public sealed class DocumentTitleResolverTests
{
    private static readonly Guid SealId = Guid.NewGuid();
    private static readonly Guid InvestigationId = Guid.NewGuid();
    private static readonly Guid LotoId = Guid.NewGuid();
    private static readonly Guid ManualId = Guid.NewGuid();
    private static readonly Guid TroubleshootingId = Guid.NewGuid();

    private static readonly CorpusDocumentTitle[] Titles =
    [
        new(SealId, "P-101 Mechanical Seal Replacement Procedure"),
        new(InvestigationId, "MR-2026-014 P-101 Repeated Mechanical Seal Failure Investigation"),
        new(LotoId, "LOTO-001 Plant Lockout Tagout Procedure"),
        new(ManualId, "P-101 Centrifugal Pump Operation and Maintenance Manual"),
        new(TroubleshootingId, "P-101 Centrifugal Pump Troubleshooting Guide")
    ];

    [Fact]
    public async Task ResolveAsync_LeadsTheDocumentWhoseTitleTheQuestionIsWrittenIn()
    {
        var resolver = CreateResolver(Titles);

        var documents = await resolver.ResolveAsync("How do I replace the mechanical seal on P-101?");

        Assert.Equal(new[] { SealId }, documents);
    }

    [Theory]
    [InlineData("what does the mechanical seal replacement procedure say about gland torque")]
    [InlineData("P-101 mechanical seal replacement procedure")]
    [InlineData("MR-2026-014 repeated mechanical seal failure investigation")]
    public async Task ResolveAsync_LeadsWhenTheQuestionCoversTheTitle(string question)
    {
        var resolver = CreateResolver(Titles);

        var documents = await resolver.ResolveAsync(question);

        Assert.Single(documents);
    }

    [Theory]
    [InlineData("What steps and PPE does LOTO-001 require before I open a pump?")]
    [InlineData("What are the common causes of P-101 overheating?")]
    [InlineData("is the torque in the P-101 manual the same as the seal procedure")]
    [InlineData("compare the P-101 manual and the troubleshooting guide on vibration limits")]
    [InlineData("what causes it")]
    public async Task ResolveAsync_DoesNotLeadOnAnythingElse(string question)
    {
        var resolver = CreateResolver(Titles);

        Assert.Empty(await resolver.ResolveAsync(question));
    }

    [Fact]
    public async Task ResolveAsync_DoesNotChooseWhenTwoTitlesMatchEqually()
    {
        var first = Guid.NewGuid();
        var second = Guid.NewGuid();
        var resolver = CreateResolver(
        [
            new(first, "P-101 Mechanical Seal Replacement Procedure"),
            new(second, "C-101 Mechanical Seal Replacement Procedure")
        ]);

        Assert.Empty(await resolver.ResolveAsync(
            "mechanical seal replacement procedure for the P-101 pump"));
    }

    [Fact]
    public async Task ResolveAsync_IgnoresTitlesTooShortToBeEvidence()
    {
        var resolver = CreateResolver([new(Guid.NewGuid(), "Seal Procedure")]);

        Assert.Empty(await resolver.ResolveAsync("seal procedure"));
    }

    [Fact]
    public async Task ResolveAsync_FailsOpenWhenTheTitlesCannotBeRead()
    {
        var lookup = Substitute.For<ICorpusDocumentTitleLookup>();
        lookup.ListReadyAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<CorpusDocumentTitle>>(
                new InvalidOperationException("database is down")));
        var resolver = new DocumentTitleResolver(lookup);

        Assert.Empty(await resolver.ResolveAsync("How do I replace the mechanical seal on P-101?"));
    }

    [Theory]
    [InlineData("replace", "replacement")]
    [InlineData("vibrating", "vibration")]
    [InlineData("investigate", "investigation")]
    [InlineData("procedure", "procedures")]
    [InlineData("bearing", "bearings")]
    public void TitleWord_NormalisesTheFormsThatHaveToMeet(string first, string second)
    {
        Assert.Equal(TitleWord.Normalise(first), TitleWord.Normalise(second));
    }

    [Theory]
    [InlineData("seal", "seals")]
    [InlineData("pump", "pumping")]
    public void TitleWord_TreatsPluralAndGerundFormsAsTheSameWord(string first, string second)
    {
        Assert.Equal(TitleWord.Normalise(first), TitleWord.Normalise(second));
    }

    private static DocumentTitleResolver CreateResolver(IReadOnlyList<CorpusDocumentTitle> titles)
    {
        var lookup = Substitute.For<ICorpusDocumentTitleLookup>();
        lookup.ListReadyAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(titles));
        return new DocumentTitleResolver(lookup);
    }
}
