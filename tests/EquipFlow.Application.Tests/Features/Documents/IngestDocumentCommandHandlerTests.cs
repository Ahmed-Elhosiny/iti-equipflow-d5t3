using EquipFlow.Application.Features.Documents.Commands.IngestDocument;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using Microsoft.Extensions.Logging.Abstractions;
using NSubstitute;

namespace EquipFlow.Application.Tests.Features.Documents;

/// <summary>
/// The manager upload used to flatten the extracted text before chunking, which left the chunker
/// nothing to find sections with, and it stored no page and no equipment, which left the document
/// uncitable and invisible to a filtered search.
/// </summary>
public sealed class IngestDocumentCommandHandlerTests
{
    private const string PageOne =
        """
        P-101 Mechanical Seal Replacement Procedure
        SOP-SEAL-01, revision 1.6.

        4. Removal
        Isolate and lock out, then withdraw the gland and stationary seat.
        """;

    private const string PageTwo =
        """
        6. Installation
        Tighten the M10 nuts in a cross pattern to 45 Nm.
        """;

    [Fact]
    public async Task Handle_KeepsTheLineStructureAndStoresSectionsWithTheirPages()
    {
        var fixture = new Fixture();

        await fixture.Handler.Handle(fixture.Command("manual.pdf"), CancellationToken.None);

        // The text handed to the chunker still has its line breaks and both pages.
        Assert.Contains("\n", fixture.Chunker.ReceivedText);
        Assert.Contains("4. Removal", fixture.Chunker.ReceivedText);
        Assert.Contains("6. Installation", fixture.Chunker.ReceivedText);

        var stored = fixture.StoredChunks();
        Assert.Equal(2, stored.Count);
        Assert.Equal("4. Removal", stored[0].Metadata.Section);
        Assert.Equal(1, stored[0].Metadata.PageNumber);
        Assert.Equal("6. Installation", stored[1].Metadata.Section);
        Assert.Equal(2, stored[1].Metadata.PageNumber);
    }

    [Fact]
    public async Task Handle_StoresTheEquipmentAndLineOnEveryChunk()
    {
        var fixture = new Fixture();

        await fixture.Handler.Handle(fixture.Command("manual.pdf"), CancellationToken.None);

        var stored = fixture.StoredChunks();
        Assert.All(stored, chunk => Assert.Equal("P-101", chunk.EquipmentId));
        Assert.All(stored, chunk => Assert.Equal("Line-1", chunk.ProductionLine));
    }

    [Fact]
    public async Task Handle_HashesTheSameTextAsBeforeSoAnOldDocumentIsStillRecognised()
    {
        var fixture = new Fixture();

        await fixture.Handler.Handle(fixture.Command("manual.pdf"), CancellationToken.None);

        // The hash is still computed over the whitespace-collapsed text, which is what the upload
        // path hashed before it learned to keep structure: re-uploading a file ingested then must
        // still match rather than create a second copy of it.
        var collapsed = string.Join(' ', (PageOne + "\n\n" + PageTwo)
            .Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
        await fixture.Documents.Received(1).GetByContentHashAsync(
            DocumentContentHasher.ComputeHash(collapsed),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task Handle_WhenTheSameContentWasIngestedBefore_DoesNotIngestItAgain()
    {
        var fixture = new Fixture(existingDocument: new Document(
            "manual.pdf",
            DocumentType.EquipmentManual,
            new DocumentMetadata("OEM", "General", null, "1.6", "pdf")));

        var id = await fixture.Handler.Handle(fixture.Command("manual.pdf"), CancellationToken.None);

        Assert.Equal(fixture.ExistingId, id);
        Assert.Empty(fixture.StoredChunks());
    }

    private sealed class Fixture
    {
        public Fixture(Document? existingDocument = null)
        {
            if (existingDocument is not null)
            {
                ExistingId = existingDocument.Id;
            }

            Extractor.ExtractAsync(Arg.Any<Stream>(), Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(new ExtractedDocument(
                [
                    new ExtractedPage(1, PageOne),
                    new ExtractedPage(2, PageTwo)
                ])));

            Documents.GetByContentHashAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
                .Returns(Task.FromResult(existingDocument));

            Embeddings.GenerateEmbeddingsAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
                .Returns(call =>
                {
                    var texts = call.Arg<IReadOnlyList<string>>();
                    return Task.FromResult(texts
                        .Select(_ => new ReadOnlyMemory<float>([0.1f, 0.2f]))
                        .ToArray());
                });

            Handler = new IngestDocumentCommandHandler(
                Extractor,
                Chunker,
                Embeddings,
                Documents,
                Chunks,
                NullLogger<IngestDocumentCommandHandler>.Instance);
        }

        public IDocumentExtractor Extractor { get; } = Substitute.For<IDocumentExtractor>();

        public RecordingChunker Chunker { get; } = new();

        public IEmbeddingPort Embeddings { get; } = Substitute.For<IEmbeddingPort>();

        public IDocumentRepository Documents { get; } = Substitute.For<IDocumentRepository>();

        public IDocumentChunkRepository Chunks { get; } = Substitute.For<IDocumentChunkRepository>();

        public IngestDocumentCommandHandler Handler { get; }

        public Guid ExistingId { get; }

        public IngestDocumentCommand Command(string fileName) => new()
        {
            FileStream = new MemoryStream([1, 2, 3]),
            FileName = fileName,
            Type = DocumentType.EquipmentManual,
            Metadata = new DocumentMetadata("OEM", "General", null, "1.6", "pdf"),
            EquipmentId = "P-101",
            ProductionLine = "Line-1"
        };

        public IReadOnlyList<DocumentChunk> StoredChunks()
        {
            var calls = Chunks.ReceivedCalls()
                .Where(call => call.GetMethodInfo().Name == nameof(IDocumentChunkRepository.AddRangeAsync))
                .Select(call => call.GetArguments()[0])
                .OfType<IEnumerable<DocumentChunk>>()
                .ToList();

            return calls.SelectMany(chunks => chunks).ToList();
        }
    }

    /// <summary>
    /// A chunker that splits on the section headings the test document uses and records what it was
    /// given, so the test can prove the handler did not flatten the text first.
    /// </summary>
    private sealed class RecordingChunker : ITextChunker
    {
        public string ReceivedText { get; private set; } = string.Empty;

        public IReadOnlyList<ChunkResult> ChunkText(string text, int maxChunkSize = 500, int overlap = 50)
        {
            ReceivedText = text;
            return
            [
                new ChunkResult("[Section: 4. Removal]\nIsolate and lock out, then withdraw the gland and stationary seat.", "4. Removal"),
                new ChunkResult("[Section: 6. Installation]\nTighten the M10 nuts in a cross pattern to 45 Nm.", "6. Installation")
            ];
        }
    }
}
