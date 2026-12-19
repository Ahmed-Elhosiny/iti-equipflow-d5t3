using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using NSubstitute;

namespace EquipFlow.Application.Tests.Search;

public sealed class DocumentCodeResolverTests
{
    [Fact]
    public async Task ResolveAsync_ReturnsTheDocumentWhenTheCodeIdentifiesExactlyOne()
    {
        var documentId = Guid.NewGuid();
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        lookup.FindByCodeAsync("LOTO-001", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>([documentId]));
        var resolver = new DocumentCodeResolver(lookup);

        var documents = await resolver.ResolveAsync(
            "What steps and PPE does LOTO-001 require before I open a pump?");

        Assert.Equal(new[] { documentId }, documents);
    }

    [Fact]
    public async Task ResolveAsync_IgnoresACodeThatSpansSeveralDocuments()
    {
        // An equipment tag names a machine and several documents, so it does not lead anything.
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        lookup.FindByCodeAsync("P-101", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>([Guid.NewGuid(), Guid.NewGuid()]));
        var resolver = new DocumentCodeResolver(lookup);

        Assert.Empty(await resolver.ResolveAsync("P-101 electrical isolation MCC breaker?"));
    }

    [Fact]
    public async Task ResolveAsync_IgnoresACodeThatResolvesToNothing()
    {
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        lookup.FindByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>()));
        var resolver = new DocumentCodeResolver(lookup);

        Assert.Empty(await resolver.ResolveAsync("what does LOTO-002 require"));
    }

    [Fact]
    public async Task ResolveAsync_ReturnsNothingWhenTheQuestionNamesNoCode()
    {
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        var resolver = new DocumentCodeResolver(lookup);

        Assert.Empty(await resolver.ResolveAsync("how to bake a cake"));
        await lookup.DidNotReceive().FindByCodeAsync(
            Arg.Any<string>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task ResolveAsync_FailsOpenWhenTheCorpusCannotBeRead()
    {
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        lookup.FindByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromException<IReadOnlyList<Guid>>(new InvalidOperationException("database is down")));
        var resolver = new DocumentCodeResolver(lookup);

        Assert.Empty(await resolver.ResolveAsync("What steps does LOTO-001 require?"));
    }
}
