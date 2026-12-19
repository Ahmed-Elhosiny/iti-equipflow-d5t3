using EquipFlow.Application.Documents.Queries;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using NSubstitute;

namespace EquipFlow.Application.Tests.Documents;

/// <summary>
/// The reading view opens a document and shows its sections in document order, so a citation can be
/// checked against the source. There is no stored position, so the page and the section's own number
/// are what order it.
/// </summary>
public sealed class GetDocumentChunksQueryHandlerTests
{
    [Fact]
    public async Task Handle_OrdersByPageThenByTheSectionsOwnNumber()
    {
        var document = CreateDocument();
        var stored = new[]
        {
            Chunk(document.Id, "10. Post-installation checks", 3, "a"),
            Chunk(document.Id, "2. Tools", 2, "b"),
            Chunk(document.Id, "10. Post-installation checks", 3, "c"),
            Chunk(document.Id, "1. Scope", 1, "d")
        };

        var result = await Handle(document, stored);

        Assert.NotNull(result);
        // Page first, then 1 before 2 before 10, which a plain string sort gets backwards.
        Assert.Equal(["1. Scope", "2. Tools", "10. Post-installation checks", "10. Post-installation checks"],
            result!.Select(chunk => chunk.Section));
        Assert.Equal([1, 2, 3, 3], result.Select(chunk => chunk.Page));
    }

    [Fact]
    public async Task Handle_PutsChunksWithoutAPageLast()
    {
        var document = CreateDocument();
        var stored = new[]
        {
            Chunk(document.Id, "4. Removal", null, "no page"),
            Chunk(document.Id, "1. Scope", 1, "page one")
        };

        var result = await Handle(document, stored);

        Assert.NotNull(result);
        Assert.Equal("1. Scope", result![0].Section);
        Assert.Null(result[1].Page);
    }

    [Fact]
    public async Task Handle_ReturnsTheTextSectionAndPageOfEachChunk()
    {
        var document = CreateDocument();
        var chunk = Chunk(document.Id, "6. Installation", 7, "Tighten the M10 nuts to 45 Nm.");

        var result = await Handle(document, [chunk]);

        var listed = Assert.Single(result!);
        Assert.Equal(chunk.Id, listed.Id);
        Assert.Equal("6. Installation", listed.Section);
        Assert.Equal(7, listed.Page);
        Assert.Equal("Tighten the M10 nuts to 45 Nm.", listed.Content);
    }

    [Fact]
    public async Task Handle_ReturnsNullWhenTheDocumentDoesNotExist()
    {
        var documents = Substitute.For<IDocumentRepository>();
        documents.GetByIdAsync(Arg.Any<Guid>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Document?>(null));
        var chunks = Substitute.For<IDocumentChunkRepository>();

        var handler = new GetDocumentChunksQueryHandler(documents, chunks);

        var result = await handler.Handle(new GetDocumentChunksQuery(Guid.NewGuid()), CancellationToken.None);

        Assert.Null(result);
    }

    private static async Task<IReadOnlyList<DocumentChunkDto>?> Handle(
        Document document,
        IReadOnlyList<DocumentChunk> stored)
    {
        var documents = Substitute.For<IDocumentRepository>();
        documents.GetByIdAsync(document.Id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<Document?>(document));

        var chunks = Substitute.For<IDocumentChunkRepository>();
        chunks.GetByDocumentIdAsync(document.Id, Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(stored));

        var handler = new GetDocumentChunksQueryHandler(documents, chunks);
        return await handler.Handle(new GetDocumentChunksQuery(document.Id), CancellationToken.None);
    }

    private static Document CreateDocument() => new(
        "P-101 Mechanical Seal Replacement Procedure",
        DocumentType.EquipmentManual,
        new DocumentMetadata("OEM", "General", 1, "1.6", "pdf"));

    private static DocumentChunk Chunk(Guid documentId, string section, int? page, string content) =>
        new(
            documentId,
            content,
            new DocumentMetadata("OEM", section, page, "1.6", "pdf"),
            content.Split(' ').Length);
}
