using EquipFlow.Application.Features.Documents.Chunking;
using EquipFlow.Application.Ports;
using EquipFlow.Domain.Entities;
using Microsoft.Extensions.Logging;
using MediatR;
using EquipFlow.Domain.Enums;

namespace EquipFlow.Application.Features.Documents.Commands.IngestDocument;

public sealed class IngestDocumentCommandHandler
    : IRequestHandler<IngestDocumentCommand, Guid>
{
    private readonly IDocumentExtractor _extractor;
    private readonly ITextChunker _chunker;
    private readonly IEmbeddingPort _embeddingPort;
    private readonly IDocumentRepository _documentRepository;
    private readonly IDocumentChunkRepository _documentChunkRepository;
    private readonly ILogger<IngestDocumentCommandHandler> _logger;

    public IngestDocumentCommandHandler(
        IDocumentExtractor extractor,
        ITextChunker chunker,
        IEmbeddingPort embeddingPort,
        IDocumentRepository documentRepository,
        IDocumentChunkRepository documentChunkRepository,
        ILogger<IngestDocumentCommandHandler> logger)
    {
        _extractor = extractor;
        _chunker = chunker;
        _embeddingPort = embeddingPort;
        _documentRepository = documentRepository;
        _documentChunkRepository = documentChunkRepository;
        _logger = logger;
    }

    public async Task<Guid> Handle(
        IngestDocumentCommand request,
        CancellationToken cancellationToken)
    {
        Document? document = null;

        try
        {
            // The extracted text keeps its line breaks. Collapsing them into single spaces, as this
            // used to, removed the line structure the section headings live on, so no section was
            // ever detected in an upload and every chunk carried the one section the manager typed.
            var extracted = await _extractor.ExtractAsync(
                request.FileStream,
                request.FileName,
                cancellationToken);

            // FR-010: Idempotent re-ingestion. Hash the cleaned content and short-circuit
            // if a non-failed document with the same content already exists. The hash input is
            // still the whitespace-collapsed text, so a document ingested before this change is
            // recognised as the same document rather than duplicated.
            var contentHash = DocumentContentHasher.ComputeHash(CollapseWhitespace(extracted.Text));
            var existing = await _documentRepository.GetByContentHashAsync(contentHash, cancellationToken);
            if (existing is not null && existing.Status != DocumentStatus.Failed)
            {
                _logger.LogInformation(
                    "Document {FileName} matches existing document {DocumentId} by content hash. Skipping re-ingestion.",
                    request.FileName,
                    existing.Id);
                return existing.Id;
            }

            // The file name is the document's title, so the title page is recognised the same way a
            // seed document's is.
            var documentTitle = Path.GetFileNameWithoutExtension(request.FileName);
            var planned = DocumentChunkPlan.Plan(_chunker, extracted, documentTitle);
            if (planned.Count == 0)
            {
                // A file that is nothing but its own title page: keep that page rather than store a
                // document with no chunks at all.
                planned = DocumentChunkPlan.Plan(_chunker, extracted, documentTitle, dropTitlePage: false);
            }

            if (planned.Count == 0)
            {
                throw new InvalidOperationException(
                    $"The extracted text of '{request.FileName}' produced no chunks.");
            }

            var chunkTexts = planned.Select(entry => entry.Chunk.Text).ToList();

            var embeddings = await _embeddingPort.GenerateEmbeddingsAsync(
                chunkTexts,
                cancellationToken);

            if (embeddings.Length != planned.Count)
                throw new InvalidOperationException("The embedding count must match the chunk count.");

            document = new Document(request.FileName, request.Type, request.Metadata);
            document.SetContentHash(contentHash);
            document.MarkAsProcessing();

            var documentChunks = new List<DocumentChunk>(planned.Count);
            for (var index = 0; index < planned.Count; index++)
            {
                var entry = planned[index];

                // CRITICAL FIX: Always create a new instance of the owned type using 'with'.
                // Sharing the same reference between Document and DocumentChunk violates 
                // EF Core's exclusive ownership rules for [Owned] types and corrupts the Change Tracker.
                var chunkMetadata = request.Metadata with
                {
                    Section = entry.Chunk.Section ?? request.Metadata.Section,
                    PageNumber = entry.PageNumber
                };

                var chunk = new DocumentChunk(
                    document.Id,
                    entry.Chunk.Text,
                    chunkMetadata,
                    entry.TokenCount,
                    request.EquipmentId,
                    request.ProductionLine);

                chunk.SetEmbedding(embeddings[index]);
                document.AddChunk(chunk);
                documentChunks.Add(chunk);
            }

            await _documentRepository.AddAsync(document, cancellationToken);
            await _documentChunkRepository.AddRangeAsync(documentChunks, cancellationToken);

            document.MarkAsReady();
            await _documentRepository.UpdateAsync(document, cancellationToken);

            return document.Id;
        }
        catch (Exception exception)
        {
            _logger.LogError(exception, "Document ingestion failed for {FileName}.", request.FileName);

            if (document is not null)
            {
                document.MarkAsFailed(exception.Message);
                await _documentRepository.UpdateAsync(document, cancellationToken);
            }

            throw new DocumentIngestionFailedException(request.FileName, exception);
        }
    }

    /// <summary>
    /// Collapses every run of whitespace to a single space.
    /// </summary>
    /// <remarks>
    /// Used only to compute the content hash, so that the same file hashes to the same value before
    /// and after the upload path started preserving structure. It is not what gets chunked.
    /// </remarks>
    private static string CollapseWhitespace(string text) =>
        string.Join(' ', text.Split((char[]?)null, StringSplitOptions.RemoveEmptyEntries));
    }
