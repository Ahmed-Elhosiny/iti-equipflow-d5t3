using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using NSubstitute;

namespace EquipFlow.Application.Tests.Search;

public sealed class CorpusVocabularyGateTests
{
    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_ReturnsTheTermsWhenTheCorpusKnowsNone()
    {
        var gate = CreateGate(known: false);

        var terms = await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?");

        Assert.NotNull(terms);
        Assert.Equal(new[] { "bake", "cake" }, terms);
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_ReturnsNullWhenTheCorpusKnowsAWord()
    {
        var gate = CreateGate(known: true);

        var terms = await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?");

        Assert.Null(terms);
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_ReturnsNullWhenThereIsNothingToCheck()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        var gate = new CorpusVocabularyGate(lookup);

        var terms = await gate.FindOutOfCorpusQuestionAsync("is it ok?");

        Assert.Null(terms);
        await lookup.DidNotReceive().AnyTermKnownAsync(
            Arg.Any<IReadOnlyCollection<string>>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_FailsOpenWhenTheCorpusCannotBeRead()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup
            .AnyTermKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<bool>(new InvalidOperationException("database is down")));
        var gate = new CorpusVocabularyGate(lookup);

        var terms = await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?");

        Assert.Null(terms);
    }

    [Fact]
    public void RefusalReason_NamesTheWordsItChecked()
    {
        var reason = CorpusVocabularyGate.RefusalReason(new[] { "bake", "cake" });

        Assert.Contains("bake, cake", reason);
        Assert.Contains("outside what this corpus covers", reason);
    }

    private static CorpusVocabularyGate CreateGate(bool known)
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup
            .AnyTermKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(known));
        return new CorpusVocabularyGate(lookup);
    }
}
