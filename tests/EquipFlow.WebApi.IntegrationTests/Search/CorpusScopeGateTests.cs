using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Application.Search.Services;
using FluentAssertions;
using NSubstitute;
using Xunit;

namespace EquipFlow.WebApi.IntegrationTests.Search;

/// <summary>
/// The two refusals a question naming a machine can earn. They read the same today, and they should
/// not: an unknown machine is a question about something this plant does not have, and a registered
/// machine with no documents is a machine waiting for its manual.
/// </summary>
public sealed class CorpusScopeGateTests
{
    private readonly ICorpusTagLookup corpus = Substitute.For<ICorpusTagLookup>();
    private readonly IMachineRegistry registry = Substitute.For<IMachineRegistry>();

    [Fact]
    public async Task ARegisteredMachineWithNoDocuments_IsRefusedAsAMachineWaitingForItsManual()
    {
        corpus.FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        registry.FindRegisteredAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(["K-501"], StringComparer.OrdinalIgnoreCase));

        var refusal = await Gate().FindAbsentEquipmentAsync("What torque does K-501 need?");

        refusal.Should().NotBeNull();
        refusal!.Tag.Should().Be("K-501");
        refusal.Kind.Should().Be(RefusalKind.MachineWithoutDocuments);
        refusal.Reason.Should().Contain("no documents have been uploaded");
        refusal.Reason.Should().NotContain("No document in the corpus covers");
    }

    [Fact]
    public async Task ATagNobodyRegistered_IsRefusedAsUnknownEquipment()
    {
        corpus.FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        registry.FindRegisteredAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));

        var refusal = await Gate().FindAbsentEquipmentAsync("What torque does K-501 need?");

        refusal.Should().NotBeNull();
        refusal!.Kind.Should().Be(RefusalKind.AbsentEquipment);
        refusal.Reason.Should().Contain("No document in the corpus covers");
    }

    [Fact]
    public async Task AMachineTheCorpusCovers_IsNotRefusedAtAll()
    {
        corpus.FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(["P-101"], StringComparer.OrdinalIgnoreCase));

        var refusal = await Gate().FindAbsentEquipmentAsync("How do I service P-101?");

        refusal.Should().BeNull();
    }

    [Fact]
    public async Task AQuestionThatNamesNoMachine_IsNotRefusedAtAll()
    {
        var refusal = await Gate().FindAbsentEquipmentAsync("How do I lock out a pump?");

        refusal.Should().BeNull();
    }

    [Fact]
    public async Task ARegistryThatCannotBeRead_LeavesTheUnknownEquipmentRefusalInPlace()
    {
        corpus.FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(new HashSet<string>(StringComparer.OrdinalIgnoreCase));
        registry.FindRegisteredAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns<IReadOnlySet<string>>(_ => throw new InvalidOperationException("registry down"));

        var refusal = await Gate().FindAbsentEquipmentAsync("What torque does K-501 need?");

        refusal.Should().NotBeNull();
        refusal!.Kind.Should().Be(RefusalKind.AbsentEquipment);
    }

    private CorpusScopeGate Gate() => new(corpus, registry);
}
