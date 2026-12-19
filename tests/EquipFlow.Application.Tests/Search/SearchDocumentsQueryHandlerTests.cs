using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Search.Models;
using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Queries;
using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Search;
using Microsoft.Extensions.Options;
using NSubstitute;

namespace EquipFlow.Application.Tests.Search;

public sealed class SearchDocumentsQueryHandlerTests
{
    [Fact]
    public async Task HandleAsync_FusesHybridResultsAndPreservesCitations()
    {
        // Arrange
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var rerankerPort = Substitute.For<IRerankerPort>();
        var queryEmbedding = new ReadOnlyMemory<float>([0.1f, 0.2f, 0.3f]);
        var overlapChunkId = Guid.NewGuid();
        var vectorOnlyChunkId = Guid.NewGuid();
        var keywordOnlyChunkId = Guid.NewGuid();
        var documentId = Guid.NewGuid();
        var vectorCitation = Citation.Create(documentId, "Maintenance Manual", 12, "Hydraulics");
        var keywordCitation = Citation.Create(documentId, "Maintenance Manual", 14, "Valves");
        var vectorResults = new List<RetrievedChunk>
        {
            new(overlapChunkId, documentId, "Overlapping result", 0.9, vectorCitation),
            new(vectorOnlyChunkId, documentId, "Vector-only result", 0.7, vectorCitation)
        };
        var keywordResults = new List<RetrievedChunk>
        {
            new(overlapChunkId, documentId, "Overlapping result", 0.8, keywordCitation),
            new(keywordOnlyChunkId, documentId, "Keyword-only result", 0.6, keywordCitation)
        };
        var filters = SearchFilters.Create(
            equipmentId: "pump-17",
            documentType: "maintenance",
            productionLine: "line-a",
            documentVersion: "v2");

        embeddingPort.GenerateEmbeddingsAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>[]>([queryEmbedding]));
        vectorSearchPort.SearchAsync(
                Arg.Any<SearchQuery>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(vectorResults));
        keywordSearchPort.SearchAsync(Arg.Any<SearchQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(keywordResults));
        rerankerPort.RerankAsync(
                Arg.Any<SearchQuery>(),
                Arg.Any<IReadOnlyList<RetrievedChunk>>(),
                Arg.Any<CancellationToken>())
            .Returns(callInfo => callInfo.ArgAt<IReadOnlyList<RetrievedChunk>>(1));

        // Set threshold to 0.0 for this specific test to preserve existing assertions for lower-scoring mock chunks
        var testOptions = Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.0 });
        
        var handler = new SearchDocumentsQueryHandler(
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            new ReciprocalRankFusionService(),
            testOptions,
            KnownTags(),
            KnownVocabulary(),
            NoNamedDocuments(),
            NoTitleNamedDocuments(),
            rerankerPort);

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery("hydraulic valve", 10, filters),
            CancellationToken.None);

        // Assert
        Assert.False(result.IsRefusal);
        Assert.Equal(3, result.Results.Count);
        var overlapResult = Assert.Single(result.Results, item => item.ChunkId == overlapChunkId);
        Assert.Equal(vectorCitation, overlapResult.Citation);
        Assert.Contains(result.Results, item => item.ChunkId == vectorOnlyChunkId);
        Assert.Contains(result.Results, item => item.ChunkId == keywordOnlyChunkId);
        await embeddingPort.Received(1).GenerateEmbeddingsAsync(
            Arg.Is<IReadOnlyList<string>>(texts => texts.SequenceEqual(new[] { "hydraulic valve" })),
            Arg.Any<CancellationToken>());
        await vectorSearchPort.Received(1).SearchAsync(
            Arg.Is<SearchQuery>(query => query.QueryText == "hydraulic valve" && query.Filters == filters),
            queryEmbedding,
            Arg.Any<CancellationToken>());
        await keywordSearchPort.Received(1).SearchAsync(
            Arg.Is<SearchQuery>(query => query.QueryText == "hydraulic valve" && query.Filters == filters),
            Arg.Any<CancellationToken>());
        await rerankerPort.Received(1).RerankAsync(
            Arg.Any<SearchQuery>(),
            Arg.Is<IReadOnlyList<RetrievedChunk>>(chunks => chunks.Count == 3),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_ReturnsRefusalWhenBothSearchesAreEmpty()
    {
        // Arrange
        var (handler, embeddingPort, vectorSearchPort, keywordSearchPort, _) = CreateHandler(
            Array.Empty<RetrievedChunk>(),
            Array.Empty<RetrievedChunk>());

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery("missing procedure"),
            CancellationToken.None);

        // Assert
        Assert.True(result.IsRefusal);
        Assert.Empty(result.Results);
        Assert.Equal(
            "No sufficiently relevant documents found for the given query.",
            result.RefusalReason);
        await embeddingPort.Received(1).GenerateEmbeddingsAsync(
            Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<CancellationToken>());
        await vectorSearchPort.Received(1).SearchAsync(
            Arg.Any<SearchQuery>(),
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>());
        await keywordSearchPort.Received(1).SearchAsync(
            Arg.Any<SearchQuery>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_PassesFiltersToBothSearchPorts()
    {
        // Arrange
        var filters = SearchFilters.Create(equipmentId: "compressor-4", documentType: "safety");
        var (handler, _, vectorSearchPort, keywordSearchPort, _) = CreateHandler(
            [CreateChunk()],
            [CreateChunk()]);

        // Act
        await handler.Handle(
            new SearchDocumentsQuery("lockout steps", 5, filters),
            CancellationToken.None);

        // Assert
        await vectorSearchPort.Received(1).SearchAsync(
            Arg.Is<SearchQuery>(query => query.Filters == filters),
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>());
        await keywordSearchPort.Received(1).SearchAsync(
            Arg.Is<SearchQuery>(query => query.Filters == filters),
            Arg.Any<CancellationToken>());
    }

    private static (
        SearchDocumentsQueryHandler Handler,
        IEmbeddingPort EmbeddingPort,
        IVectorSearchPort VectorSearchPort,
        IKeywordSearchPort KeywordSearchPort,
        IRerankerPort RerankerPort) CreateHandler(
        IReadOnlyList<RetrievedChunk> vectorResults,
        IReadOnlyList<RetrievedChunk> keywordResults)
    {
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var rerankerPort = Substitute.For<IRerankerPort>();

        embeddingPort.GenerateEmbeddingsAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>[]>([new ReadOnlyMemory<float>([1f])]));
        vectorSearchPort.SearchAsync(
                Arg.Any<SearchQuery>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(vectorResults));
        keywordSearchPort.SearchAsync(Arg.Any<SearchQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(keywordResults));

        // Set threshold to 0.0 for tests to preserve existing mock chunk score assertions
        var testOptions = Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.0 });

        return (
            new SearchDocumentsQueryHandler(
                embeddingPort,
                vectorSearchPort,
                keywordSearchPort,
                new ReciprocalRankFusionService(),
                testOptions,
                KnownTags(),
                KnownVocabulary(),
                NoNamedDocuments(),
                NoTitleNamedDocuments(),
                rerankerPort),
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            rerankerPort);
    }

    [Fact]
    public async Task HandleAsync_RefusesWhenTheQuestionNamesEquipmentTheCorpusDoesNotCover()
    {
        // Arrange: the corpus knows no tags at all, so any tag the question names is absent.
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var tagLookup = Substitute.For<ICorpusTagLookup>();
        tagLookup
            .FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlySet<string>>(
                new HashSet<string>(StringComparer.OrdinalIgnoreCase)));

        var handler = new SearchDocumentsQueryHandler(
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            new ReciprocalRankFusionService(),
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.0 }),
            new CorpusScopeGate(tagLookup),
            KnownVocabulary(),
            NoNamedDocuments(),
            NoTitleNamedDocuments());

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery("What is the casing bolt torque on the K-501 compressor?"),
            CancellationToken.None);

        // Assert
        Assert.True(result.IsRefusal);
        Assert.Empty(result.Results);
        Assert.Contains("K-501", result.RefusalReason);
        await embeddingPort.DidNotReceive().GenerateEmbeddingsAsync(
            Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<CancellationToken>());
        await vectorSearchPort.DidNotReceive().SearchAsync(
            Arg.Any<SearchQuery>(),
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>());
    }

    private static CorpusScopeGate KnownTags()
    {
        var tagLookup = Substitute.For<ICorpusTagLookup>();
        tagLookup
            .FindKnownAsync(Arg.Any<IReadOnlyCollection<string>>(), Arg.Any<CancellationToken>())
            .Returns(call => Task.FromResult<IReadOnlySet<string>>(
                new HashSet<string>(
                    call.ArgAt<IReadOnlyCollection<string>>(0),
                    StringComparer.OrdinalIgnoreCase)));
        return new CorpusScopeGate(tagLookup);
    }

    /// <summary>
    /// A vocabulary gate that finds every word it is asked about, so a test about ranking or
    /// thresholds is not also a test about the corpus vocabulary.
    /// </summary>
    private static CorpusVocabularyGate KnownVocabulary()
    {
        var lookup = Substitute.For<ICorpusVocabularyLookup>();
        lookup.CountDocumentsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(30));
        lookup
            .CountDocumentsContainingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(10));
        return new CorpusVocabularyGate(lookup);
    }

    [Fact]
    public async Task HandleAsync_RefusesAQuestionThatSharesNoWordWithTheCorpus()
    {
        // Arrange: the corpus uses none of the question's words, which is the cake case.
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var vocabularyLookup = Substitute.For<ICorpusVocabularyLookup>();
        vocabularyLookup.CountDocumentsAsync(Arg.Any<CancellationToken>()).Returns(Task.FromResult(30));
        vocabularyLookup
            .CountDocumentsContainingAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult(0));

        var handler = new SearchDocumentsQueryHandler(
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            new ReciprocalRankFusionService(),
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.40 }),
            KnownTags(),
            new CorpusVocabularyGate(vocabularyLookup),
            NoNamedDocuments(),
            NoTitleNamedDocuments());

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery("How to bake a cake?"),
            CancellationToken.None);

        // Assert
        Assert.True(result.IsRefusal);
        Assert.Equal(RefusalKind.OutOfCorpus, result.Kind);
        Assert.Empty(result.Results);
        Assert.Contains("bake", result.RefusalReason);
        Assert.Contains("cake", result.RefusalReason);
        await vocabularyLookup.Received(1).CountDocumentsContainingAsync(
            "bake",
            Arg.Any<CancellationToken>());
        await vocabularyLookup.Received(1).CountDocumentsContainingAsync(
            "cake",
            Arg.Any<CancellationToken>());
        // Nothing is embedded and nothing is retrieved: the refusal happens before the vector call,
        // which is what makes it independent of the score.
        await embeddingPort.DidNotReceive().GenerateEmbeddingsAsync(
            Arg.Any<IReadOnlyList<string>>(),
            Arg.Any<CancellationToken>());
        await vectorSearchPort.DidNotReceive().SearchAsync(
            Arg.Any<SearchQuery>(),
            Arg.Any<ReadOnlyMemory<float>>(),
            Arg.Any<CancellationToken>());
        await keywordSearchPort.DidNotReceive().SearchAsync(
            Arg.Any<SearchQuery>(),
            Arg.Any<CancellationToken>());
    }

    /// <summary>
    /// A resolver that finds no document code in the question, so a test about ranking is not also
    /// a test about named documents.
    /// </summary>
    private static DocumentCodeResolver NoNamedDocuments()
    {
        var lookup = Substitute.For<ICorpusDocumentCodeLookup>();
        lookup
            .FindByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>(Array.Empty<Guid>()));
        return new DocumentCodeResolver(lookup);
    }

    [Fact]
    public async Task HandleAsync_PutsThePassagesOfADocumentNamedInTheQuestionFirst()
    {
        // Arrange: the reader names LOTO-001, and the fused retrieval prefers another document,
        // which is what happened when the pump schedule came back for the lockout question.
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var documentId = Guid.NewGuid();
        var lotoDocumentId = Guid.NewGuid();
        var lotoChunkId = Guid.NewGuid();
        var otherChunkId = Guid.NewGuid();

        embeddingPort.GenerateEmbeddingsAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>[]>([new ReadOnlyMemory<float>([0.1f])]));
        vectorSearchPort.SearchAsync(
                Arg.Any<SearchQuery>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(
            [
                new(otherChunkId, documentId, "Pump schedule overhaul", 0.5,
                    Citation.Create(documentId, "PM-100 Pump Schedule", 7, "Overhaul"))
            ]));
        keywordSearchPort.SearchAsync(Arg.Any<SearchQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(Array.Empty<RetrievedChunk>()));
        keywordSearchPort.SearchWithinDocumentsAsync(
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(
            [
                // A keyword rank, far below the relevance threshold: the passage is here because
                // the reader named the document, not because of its score.
                new(lotoChunkId, lotoDocumentId, "Six-step lockout sequence", 0.04,
                    Citation.Create(lotoDocumentId, "LOTO-001 Plant Lockout Tagout Procedure", 6, "5. The Six-Step LOTO Sequence"))
            ]));

        var codeLookup = Substitute.For<ICorpusDocumentCodeLookup>();
        codeLookup.FindByCodeAsync("LOTO-001", Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>([lotoDocumentId]));

        var handler = new SearchDocumentsQueryHandler(
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            new ReciprocalRankFusionService(),
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.40 }),
            KnownTags(),
            KnownVocabulary(),
            new DocumentCodeResolver(codeLookup),
            NoTitleNamedDocuments());

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery(
                "What steps and PPE does LOTO-001 require before I open a pump?"),
            CancellationToken.None);

        // Assert
        Assert.False(result.IsRefusal);
        Assert.Equal(lotoChunkId, result.Results[0].ChunkId);
        Assert.Contains(result.Results, item => item.ChunkId == otherChunkId);
        await keywordSearchPort.Received(1).SearchWithinDocumentsAsync(
            Arg.Is<IReadOnlyList<string>>(terms => terms.Contains("loto") && terms.Contains("ppe")),
            Arg.Is<IReadOnlyCollection<Guid>>(ids => ids.SequenceEqual(new[] { lotoDocumentId })),
            Arg.Any<int>(),
            Arg.Any<CancellationToken>());
    }

    [Fact]
    public async Task HandleAsync_AnswersNormallyWhenTheNamedDocumentHasNoPassage()
    {
        // The reader names a document that does not cover the question: the boost contributes
        // nothing and the answer comes from retrieval, not from a refusal.
        var embeddingPort = Substitute.For<IEmbeddingPort>();
        var vectorSearchPort = Substitute.For<IVectorSearchPort>();
        var keywordSearchPort = Substitute.For<IKeywordSearchPort>();
        var documentId = Guid.NewGuid();
        var namedDocumentId = Guid.NewGuid();
        var otherChunkId = Guid.NewGuid();

        embeddingPort.GenerateEmbeddingsAsync(Arg.Any<IReadOnlyList<string>>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<ReadOnlyMemory<float>[]>([new ReadOnlyMemory<float>([0.1f])]));
        vectorSearchPort.SearchAsync(
                Arg.Any<SearchQuery>(),
                Arg.Any<ReadOnlyMemory<float>>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(
            [
                new(otherChunkId, documentId, "Torque table", 0.5,
                    Citation.Create(documentId, "P-101 Manual", 4, "Torque"))
            ]));
        keywordSearchPort.SearchAsync(Arg.Any<SearchQuery>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(Array.Empty<RetrievedChunk>()));
        keywordSearchPort.SearchWithinDocumentsAsync(
                Arg.Any<IReadOnlyList<string>>(),
                Arg.Any<IReadOnlyCollection<Guid>>(),
                Arg.Any<int>(),
                Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<RetrievedChunk>>(Array.Empty<RetrievedChunk>()));

        var codeLookup = Substitute.For<ICorpusDocumentCodeLookup>();
        codeLookup.FindByCodeAsync(Arg.Any<string>(), Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<Guid>>([namedDocumentId]));

        var handler = new SearchDocumentsQueryHandler(
            embeddingPort,
            vectorSearchPort,
            keywordSearchPort,
            new ReciprocalRankFusionService(),
            Microsoft.Extensions.Options.Options.Create(new AgenticOptions { MinRelevanceScore = 0.40 }),
            KnownTags(),
            KnownVocabulary(),
            new DocumentCodeResolver(codeLookup),
            NoTitleNamedDocuments());

        // Act
        var result = await handler.Handle(
            new SearchDocumentsQuery("What is the casing bolt torque, per PM-100?"),
            CancellationToken.None);

        // Assert
        Assert.False(result.IsRefusal);
        Assert.Equal(otherChunkId, result.Results[0].ChunkId);
    }

    private static DocumentTitleResolver NoTitleNamedDocuments()
    {
        var lookup = Substitute.For<ICorpusDocumentTitleLookup>();
        lookup
            .ListReadyAsync(Arg.Any<CancellationToken>())
            .Returns(Task.FromResult<IReadOnlyList<CorpusDocumentTitle>>(Array.Empty<CorpusDocumentTitle>()));
        return new DocumentTitleResolver(lookup);
    }

    private static RetrievedChunk CreateChunk() => new(
        Guid.NewGuid(),
        Guid.NewGuid(),
        "Relevant search result",
        0.8,
        Citation.Create(Guid.NewGuid(), "Safety Manual", 3));
}
