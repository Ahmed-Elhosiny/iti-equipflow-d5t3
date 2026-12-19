using EquipFlow.Application.Options;
using EquipFlow.Application.Ports;
using EquipFlow.Application.Search.Models;
using EquipFlow.Application.Search.Ports;
using EquipFlow.Application.Search.Services;
using EquipFlow.Domain.Search;
using MediatR;
using Microsoft.Extensions.Options;

namespace EquipFlow.Application.Search.Queries;

public sealed class SearchDocumentsQueryHandler
    : IRequestHandler<SearchDocumentsQuery, SearchDocumentsQueryResult>
{
    private const string RefusalReason =
        "No sufficiently relevant documents found for the given query.";

    /// <summary>
    /// How many sections the named document contributes ahead of everything else. Five, because a
    /// question can need two sections of one document and the pass can only offer what it finds:
    /// "What steps and PPE does LOTO-001 require before I open a pump?" needs section 4 (PPE) and
    /// section 5 (the six steps), and four of that document's ten sections match any of the
    /// question's words. A cap of three would have been a coin toss between them.
    /// </summary>
    private const int MaxNamedDocumentPassages = 5;

    private readonly IEmbeddingPort _embeddingPort;
    private readonly IVectorSearchPort _vectorSearchPort;
    private readonly IKeywordSearchPort _keywordSearchPort;
    private readonly ReciprocalRankFusionService _fusionService;
    private readonly IRerankerPort? _rerankerPort;
    private readonly CorpusScopeGate _scopeGate;
    private readonly CorpusVocabularyGate _vocabularyGate;
    private readonly DocumentCodeResolver _codeResolver;
    private readonly DocumentTitleResolver _titleResolver;
    private readonly double _relevanceThreshold;

    public SearchDocumentsQueryHandler(
        IEmbeddingPort embeddingPort,
        IVectorSearchPort vectorSearchPort,
        IKeywordSearchPort keywordSearchPort,
        ReciprocalRankFusionService fusionService,
        IOptions<AgenticOptions> options,
        CorpusScopeGate scopeGate,
        CorpusVocabularyGate vocabularyGate,
        DocumentCodeResolver codeResolver,
        DocumentTitleResolver titleResolver,
        IRerankerPort? rerankerPort = null)
    {
        _embeddingPort = embeddingPort;
        _vectorSearchPort = vectorSearchPort;
        _keywordSearchPort = keywordSearchPort;
        _fusionService = fusionService;
        _rerankerPort = rerankerPort;
        _scopeGate = scopeGate;
        _vocabularyGate = vocabularyGate;
        _codeResolver = codeResolver;
        _titleResolver = titleResolver;
        _relevanceThreshold = options.Value.MinRelevanceScore;
    }

    /// <summary>
    /// The documents the reader named: by a code ("LOTO-001") or by writing the question in a
    /// document's own title words ("mechanical seal replacement procedure"). Both are instructions
    /// about where to look, so both make their document lead.
    /// </summary>
    private async Task<IReadOnlyList<Guid>> ResolveNamedDocumentsAsync(
        string? queryText,
        CancellationToken cancellationToken)
    {
        var byCode = await _codeResolver.ResolveAsync(queryText, cancellationToken);
        if (byCode.Count > 0)
        {
            return byCode;
        }

        return await _titleResolver.ResolveAsync(queryText, cancellationToken);
    }

    public async Task<SearchDocumentsQueryResult> Handle(
        SearchDocumentsQuery request,
        CancellationToken cancellationToken)
    {
        // A machine the corpus has no document for is refused here, before retrieval and before
        // any score is computed. This is the check a relevance threshold cannot make.
        var absentEquipment = await _scopeGate.FindAbsentEquipmentAsync(
            request.QueryText,
            cancellationToken);
        if (absentEquipment is not null)
        {
            return SearchDocumentsQueryResult.Refused(
                CorpusScopeGate.RefusalReason(absentEquipment),
                RefusalKind.AbsentEquipment);
        }

        // The second half of the same check: a question that shares no content word with the plant
        // documents is not a question this corpus can answer, and no relevance score can say so.
        // A passage found by one retriever scores 0.5 whatever its similarity, so without this the
        // nearest page on any topic clears a 0.40 threshold and gets quoted.
        var outOfCorpus = await _vocabularyGate.FindOutOfCorpusQuestionAsync(
            request.QueryText,
            cancellationToken);
        if (outOfCorpus is not null)
        {
            return SearchDocumentsQueryResult.Refused(
                CorpusVocabularyGate.RefusalReason(outOfCorpus),
                RefusalKind.OutOfCorpus);
        }

        // A document code the reader typed is an instruction about where to look, so that document
        // leads. Only a code that identifies exactly one document counts; an equipment tag names a
        // machine and spans several, so it is left to the equipment filter and to retrieval.
        var namedDocumentIds = await ResolveNamedDocumentsAsync(request.QueryText, cancellationToken);

        var query = SearchQuery.Create(request.QueryText, request.TopK, request.Filters);
        var embeddings = await _embeddingPort.GenerateEmbeddingsAsync(
            [request.QueryText],
            cancellationToken);

        if (embeddings.Length != 1)
        {
            throw new InvalidOperationException(
                "The embedding service must return exactly one embedding for a single query.");
        }

        // Execute sequentially to prevent EF Core DbContext thread-safety violations.
        // DbContext is Scoped and not thread-safe; parallel queries on the same context crash.
        var vectorResults = await _vectorSearchPort.SearchAsync(
            query,
            embeddings[0],
            cancellationToken);
            
        var keywordResults = await _keywordSearchPort.SearchAsync(query, cancellationToken);

        IReadOnlyList<RetrievedChunk> candidates = _fusionService.Fuse(
            vectorResults,
            keywordResults);

        if (_rerankerPort is not null)
        {
            candidates = await _rerankerPort.RerankAsync(
                query,
                candidates,
                cancellationToken);
        }

        // The named document leads. Its passages are ranked inside that document by any term of the
        // question rather than by all of them, because a question written the way a person speaks
        // it matches no chunk anywhere under AND semantics, which is how a boiler or a pump
        // schedule ends up quoting an answer to a question about the lockout procedure.
        var leading = new List<RetrievedChunk>();
        if (namedDocumentIds.Count > 0)
        {
            var terms = ContentTermExtractor.Extract(request.QueryText);
            foreach (var documentId in namedDocumentIds)
            {
                var within = await _keywordSearchPort.SearchWithinDocumentsAsync(
                    terms,
                    new[] { documentId },
                    MaxNamedDocumentPassages,
                    cancellationToken);

                foreach (var chunk in within)
                {
                    if (leading.Any(existing => existing.ChunkId == chunk.ChunkId))
                    {
                        continue;
                    }

                    // A passage the fused retrieval already found keeps its fused score; the score
                    // on screen stays the number retrieval actually produced.
                    var fused = candidates.FirstOrDefault(candidate => candidate.ChunkId == chunk.ChunkId);
                    leading.Add(fused ?? chunk);
                }
            }

            leading = leading.Take(MaxNamedDocumentPassages).ToList();
        }

        var leadingIds = leading.Select(chunk => chunk.ChunkId).ToHashSet();

        var relevantCandidates = leading
            .Concat(candidates.Where(candidate =>
                !leadingIds.Contains(candidate.ChunkId)
                && candidate.Score >= _relevanceThreshold))
            .Take(request.TopK)
            .ToList();

        if (relevantCandidates.Count == 0)
        {
            return SearchDocumentsQueryResult.Refused(RefusalReason);
        }

        var results = relevantCandidates
            .Select((candidate, index) => SearchResult.Create(
                candidate.ChunkId,
                candidate.DocumentId,
                candidate.Content,
                candidate.Score,
                index + 1,
                candidate.Citation))
            .ToList();

        return SearchDocumentsQueryResult.Success(results);
    }
    }
