using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using EquipFlow.Infrastructure.Persistence;
using NSubstitute;

namespace EquipFlow.Infrastructure.Tests.Search;

/// <summary>
/// The title rule measured against the real 30 seed titles rather than a fixture: it has to fire on
/// the questions that name a document in its own words, and stay silent on the questions that were
/// written to try to make it fire wrongly.
/// </summary>
public sealed class DocumentTitleResolverOnSeedTitlesTests
{
    private static readonly IReadOnlyList<CorpusDocumentTitle> SeedTitles = SeedDocumentLoader.Load()
        .Select((document, index) => new CorpusDocumentTitle(
            Guid.Parse($"00000000-0000-0000-0000-{index:D12}"),
            document.Title))
        .ToList();

    [Theory]
    [InlineData("How do I replace the mechanical seal on P-101?", "P-101 Mechanical Seal Replacement Procedure")]
    [InlineData("what does the mechanical seal replacement procedure say about gland torque", "P-101 Mechanical Seal Replacement Procedure")]
    [InlineData("P-101 mechanical seal replacement procedure", "P-101 Mechanical Seal Replacement Procedure")]
    [InlineData("which procedure covers mechanical seal replacement for C-101", "P-101 Mechanical Seal Replacement Procedure")]
    [InlineData("MR-2026-014 repeated mechanical seal failure investigation", "MR-2026-014 P-101 Repeated Mechanical Seal Failure Investigation")]
    [InlineData("LOTO-001 lockout tagout procedure steps", "LOTO-001 Plant Lockout Tagout Procedure")]
    public async Task ResolveAsync_LeadsWithTheDocumentTheQuestionNames(
        string question,
        string expectedTitle)
    {
        var documents = await CreateResolver().ResolveAsync(question);

        var document = Assert.Single(documents);
        Assert.Equal(SeedTitles.Single(title => title.Title == expectedTitle).Id, document);
    }

    [Theory]
    [InlineData("What are the common causes of P-101 overheating?")]
    [InlineData("What steps and PPE does LOTO-001 require before I open a pump?")]
    [InlineData("What is the casing bolt torque on the K-501 compressor?")]
    [InlineData("why does the P-101 pump keep overheating")]
    [InlineData("what do I have to do before opening a pump, per LOTO-001")]
    [InlineData("walk me through swapping the mechanical seal on the P-101 pump")]
    [InlineData("what causes it")]
    [InlineData("how do I fix it")]
    [InlineData("is the LOTO-001 step list the same as the one in the seal procedure")]
    [InlineData("what does PM-100 say about the 8000 hour overhaul and does it match the seal procedure")]
    [InlineData("compare the P-101 manual and the troubleshooting guide on vibration limits")]
    [InlineData("how do I check belt tracking on CV-101")]
    [InlineData("when should I replace the boiler safety valve")]
    [InlineData("does the seal procedure apply to P-201")]
    [InlineData("is the torque in the P-101 manual the same as the seal procedure")]
    public async Task ResolveAsync_StaysSilentWhenTheQuestionNamesNoDocument(string question)
    {
        Assert.Empty(await CreateResolver().ResolveAsync(question));
    }

    private static DocumentTitleResolver CreateResolver()
    {
        var lookup = Substitute.For<ICorpusDocumentTitleLookup>();
        lookup.ListReadyAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(SeedTitles));
        return new DocumentTitleResolver(lookup);
    }
}
