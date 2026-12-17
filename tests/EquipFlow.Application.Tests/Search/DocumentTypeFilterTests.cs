using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Tests.Search;

public sealed class DocumentTypeFilterTests
{
    [Theory]
    [InlineData("SafetyProcedure", DocumentType.SafetyProcedure)]
    [InlineData("safetyprocedure", DocumentType.SafetyProcedure)]
    [InlineData("  MaintenanceReport  ", DocumentType.MaintenanceReport)]
    [InlineData("EquipmentManual", DocumentType.EquipmentManual)]
    public void Resolve_AcceptsAnEnumNameWhateverItsCasing(string requested, DocumentType expected)
    {
        Assert.Equal(expected, DocumentTypeFilter.Resolve(requested));
    }

    [Theory]
    [InlineData(null)]
    [InlineData("")]
    [InlineData("   ")]
    [InlineData("safety procedure")]
    [InlineData("SafetyProcedures")]
    [InlineData("3")]
    public void Resolve_ReturnsNoFilterRatherThanGuessing(string? requested)
    {
        Assert.Null(DocumentTypeFilter.Resolve(requested));
    }
}
