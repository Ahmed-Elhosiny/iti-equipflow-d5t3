using EquipFlow.Application.Documents.Queries;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using NSubstitute;

namespace EquipFlow.Application.Tests.Documents;

/// <summary>
/// The documents list showed a dash in the Machine and Line columns because the DTO had no such
/// fields, even though ingestion stores both on the chunks.
/// </summary>
public sealed class GetDocumentsQueryHandlerTests
{
    [Fact]
    public async Task Handle_ReadsTheEquipmentAndLineOffTheChunks()
    {
        var document = new Document(
            "P-101 Mechanical Seal Replacement Procedure",
            DocumentType.EquipmentManual,
            new DocumentMetadata("OEM", "General", 1, "1.6", "pdf"));

        var repository = Substitute.For<IDocumentRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Document>>([document]));
        repository.GetPlacementsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<DocumentPlacement>>(
                [new DocumentPlacement(document.Id, "P-101", "Line-1")]));

        var handler = new GetDocumentsQueryHandler(repository);

        var result = await handler.Handle(new GetDocumentsQuery(), CancellationToken.None);

        var listed = Assert.Single(result);
        Assert.Equal("P-101", listed.Equipment);
        Assert.Equal("Line-1", listed.ProductionLine);
    }

    [Fact]
    public async Task Handle_LeavesThePlacementEmptyForAPlantWideDocument()
    {
        var document = new Document(
            "Plant Emergency Response Plan",
            DocumentType.SafetyProcedure,
            new DocumentMetadata("HSE", "General", 1, "2.0", "pdf"));

        var repository = Substitute.For<IDocumentRepository>();
        repository.GetAllAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Document>>([document]));
        repository.GetPlacementsAsync(Arg.Any<IReadOnlyList<Guid>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<DocumentPlacement>>([]));

        var handler = new GetDocumentsQueryHandler(repository);

        var result = await handler.Handle(new GetDocumentsQuery(), CancellationToken.None);

        var listed = Assert.Single(result);
        Assert.Null(listed.Equipment);
        Assert.Null(listed.ProductionLine);
    }
}
