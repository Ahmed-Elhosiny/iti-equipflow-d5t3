using EquipFlow.Application.Agentic.Contracts;
using EquipFlow.Application.Agentic.Services;

namespace EquipFlow.Application.Tests.Agentic.Services;

public sealed class DiagnosticStepEvidenceResolverTests
{
    private static readonly Guid AlarmChunkId = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid SealChunkId = Guid.Parse("22222222-2222-2222-2222-222222222222");
    private static readonly Guid TorqueChunkId = Guid.Parse("33333333-3333-3333-3333-333333333333");

    private static readonly IReadOnlyList<EvidenceChunk> Evidence =
    [
        new(AlarmChunkId, "Vibration alarm is 4.5 mm/s rms, trip is 7.1 mm/s rms, measured on the bearing housing.", 0.5, Guid.NewGuid(), "P-101 Centrifugal Pump Operation and Maintenance Manual", 6, "Condition Monitoring"),
        new(SealChunkId, "The seal flush orifice is 3.0 mm and must be clear; a blocked orifice causes the seal to run dry.", 0.5, Guid.NewGuid(), "P-101 Mechanical Seal Replacement Procedure", 3, "Flush Plan"),
        new(TorqueChunkId, "Casing and volute bolts are M16 8.8 torqued to 190 Nm in three passes.", 0.5, Guid.NewGuid(), "P-101 Centrifugal Pump Operation and Maintenance Manual", 8, "7. Torque Specifications")
    ];

    [Fact]
    public void AttachEvidence_KeepsAnIdentifierThatNamesAPassageThePlannerWasGiven()
    {
        var plan = Plan(new DiagnosticStep("Anything at all", SealChunkId.ToString()));

        var resolved = DiagnosticStepEvidenceResolver.AttachEvidence(plan, Evidence);

        Assert.Equal(SealChunkId.ToString(), resolved.Steps[0].EvidenceChunkId);
    }

    [Fact]
    public void AttachEvidence_ReplacesAnInventedIdentifierWithThePassageTheStepCameFrom()
    {
        var plan = Plan(new DiagnosticStep(
            "Confirm the vibration alarm at 4.5 mm/s rms and the 7.1 mm/s rms trip before running.",
            Guid.NewGuid().ToString()));

        var resolved = DiagnosticStepEvidenceResolver.AttachEvidence(plan, Evidence);

        Assert.Equal(AlarmChunkId.ToString(), resolved.Steps[0].EvidenceChunkId);
    }

    [Fact]
    public void AttachEvidence_ResolvesANullIdentifierFromTheStepWording()
    {
        var plan = Plan(new DiagnosticStep(
            "Clear the seal flush orifice, which is 3.0 mm, and confirm flow.",
            null));

        var resolved = DiagnosticStepEvidenceResolver.AttachEvidence(plan, Evidence);

        Assert.Equal(SealChunkId.ToString(), resolved.Steps[0].EvidenceChunkId);
    }

    [Fact]
    public void AttachEvidence_LeavesAStepUnattachedWhenNoPassageSupportsIt()
    {
        var plan = Plan(new DiagnosticStep(
            "Notify the shift supervisor and raise a follow-up inspection.",
            null));

        var resolved = DiagnosticStepEvidenceResolver.AttachEvidence(plan, Evidence);

        Assert.Null(resolved.Steps[0].EvidenceChunkId);
    }

    [Fact]
    public void AttachEvidence_LeavesTheRestOfThePlanAlone()
    {
        var plan = new DiagnosticPlanOutput(
            [new DiagnosticStep("Check the 190 Nm casing bolt torque.", null)],
            [new SafetyPrerequisite("Isolate and lock out the pump.", true)],
            "Vibration with falling discharge pressure.");

        var resolved = DiagnosticStepEvidenceResolver.AttachEvidence(plan, Evidence);

        Assert.Equal(TorqueChunkId.ToString(), resolved.Steps[0].EvidenceChunkId);
        Assert.Equal("Isolate and lock out the pump.", Assert.Single(resolved.SafetyPrerequisites).Description);
        Assert.Equal("Vibration with falling discharge pressure.", resolved.Reasoning);
    }

    private static DiagnosticPlanOutput Plan(params DiagnosticStep[] steps) =>
        new(steps, [], "reasoning");
}
