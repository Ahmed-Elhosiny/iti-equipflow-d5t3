using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using NSubstitute;

namespace EquipFlow.Application.Tests.Search;

public sealed class CorpusVocabularyGateTests
{
    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_RefusesWhenTheCorpusUsesNoneOfTheWords()
    {
        var gate = CreateGate(("bake", 0), ("cake", 0));

        var check = await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?");

        Assert.NotNull(check);
        Assert.Equal(30, check.DocumentCount);
        Assert.Equal(new[] { "bake", "cake" }, check.Terms.Select(term => term.Term));
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_RefusesWhenOneOrdinaryWordBridgesAnUnknownQuestion()
    {
        // "play" is in one document, "football" in none: one shared word is not a subject.
        var gate = CreateGate(("play", 1), ("football", 0));

        var check = await gate.FindOutOfCorpusQuestionAsync("How to play football");

        Assert.NotNull(check);
        Assert.Contains(check.Terms, term => term.Term == "football" && term.DocumentCount == 0);
        Assert.Contains(check.Terms, term => term.Term == "play" && term.DocumentCount == 1);
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_PassesWhenTwoWordsOfTheQuestionAreInTheCorpus()
    {
        var gate = CreateGate(("casing", 7), ("torque", 11), ("501", 0));

        var check = await gate.FindOutOfCorpusQuestionAsync(
            "What is the casing bolt torque on the K-501 compressor?");

        Assert.Null(check);
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_PassesATerseQuestionMadeOnlyOfCorpusWords()
    {
        // "what causes it" and "cavitation" carry no word the corpus lacks, so they are questions
        // for retrieval even though they are short.
        var gate = CreateGate(("causes", 25));

        Assert.Null(await gate.FindOutOfCorpusQuestionAsync("what causes it"));
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_StopsCountingOnceTwoWordsAreFound()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup.CountDocumentsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(30));
        lookup.CountDocumentsContainingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(5));
        var gate = new CorpusVocabularyGate(lookup);

        Assert.Null(await gate.FindOutOfCorpusQuestionAsync(
            "alpha bravo charlie delta echo foxtrot golf hotel"));

        await lookup.Received(2).CountDocumentsContainingAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_ReturnsNullWhenThereIsNothingToCheck()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        var gate = new CorpusVocabularyGate(lookup);

        Assert.Null(await gate.FindOutOfCorpusQuestionAsync("is it ok?"));
        await lookup.DidNotReceive().CountDocumentsAsync(Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_ReturnsNullWhenNothingIsIndexed()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup.CountDocumentsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(0));
        var gate = new CorpusVocabularyGate(lookup);

        Assert.Null(await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?"));
    }

    [Fact]
    public async Task FindOutOfCorpusQuestionAsync_FailsOpenWhenTheCorpusCannotBeRead()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup.CountDocumentsAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromException<int>(new InvalidOperationException("database is down")));
        var gate = new CorpusVocabularyGate(lookup);

        Assert.Null(await gate.FindOutOfCorpusQuestionAsync("How to bake a cake?"));
    }

    [Fact]
    public void RefusalReason_NamesTheWordsAndTheirDocumentCounts()
    {
        var check = new CorpusVocabularyCheck(
            new[] { new TermSupport("play", 1), new TermSupport("football", 0) },
            30);

        var reason = CorpusVocabularyGate.RefusalReason(check);

        Assert.Contains("play in 1 of 30 documents", reason);
        Assert.Contains("football in 0 of 30 documents", reason);
        Assert.Contains("does not cover this question", reason);
    }

    private static CorpusVocabularyGate CreateGate(params (string Term, int Documents)[] terms)
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup.CountDocumentsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(30));

        // The catch-all goes first: the most recent matching configuration wins, so the per-term
        // values below it take precedence, and a word the test did not list counts as absent.
        lookup.CountDocumentsContainingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(0));
        foreach (var (term, documents) in terms)
        {
            lookup.CountDocumentsContainingAsync(term, Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(documents));
        }

        return new CorpusVocabularyGate(lookup);
    }
}
