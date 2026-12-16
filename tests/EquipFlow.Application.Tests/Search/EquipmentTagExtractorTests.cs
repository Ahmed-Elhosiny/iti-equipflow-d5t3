using EquipFlow.Application.Search.Services;

namespace EquipFlow.Application.Tests.Search;

public sealed class EquipmentTagExtractorTests
{
    [Fact]
    public void Extract_FindsTheMachineTheQuestionNames()
    {
        var tags = EquipmentTagExtractor.Extract(
            "What is the casing bolt torque on the K-501 compressor?");

        Assert.Equal(["K-501"], tags);
    }

    [Fact]
    public void Extract_IgnoresNumbersAndFastenerSizes()
    {
        var tags = EquipmentTagExtractor.Extract(
            "casing and volute bolts torque M16 8.8 190 Nm");

        Assert.Empty(tags);
    }

    [Fact]
    public void Extract_LeavesProcedureNumbersAlone()
    {
        var tags = EquipmentTagExtractor.Extract("LOTO-001 six steps before work starts");

        Assert.Empty(tags);
    }

    [Fact]
    public void Extract_KeepsAMultiPartIdentifierTogether()
    {
        var tags = EquipmentTagExtractor.Extract("what did MR-2026-014 find about the seal?");

        Assert.Equal(["MR-2026-014"], tags);
    }

    [Fact]
    public void Extract_ReturnsEachTagOnceInOrder()
    {
        var tags = EquipmentTagExtractor.Extract(
            "Is the p-101 seal the same as the C-101 seal, and what does P-101 need?");

        Assert.Equal(["P-101", "C-101"], tags);
    }
}
