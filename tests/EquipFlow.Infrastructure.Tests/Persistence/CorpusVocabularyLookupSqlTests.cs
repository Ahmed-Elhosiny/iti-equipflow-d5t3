using EquipFlow.Domain.Enums;
using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Tests.Persistence;

/// <summary>
/// The vocabulary lookup asks Postgres whether any word of a question appears in the corpus. It
/// fails open, so a predicate the provider cannot translate would not fail a test or a request: it
/// would log a warning and let every question through, which is the failure this gate exists to
/// prevent. The adapter executes its query instead of exposing it, so this test builds the same
/// predicate and asks the provider for the SQL it would send. It is a replica, and a replica can
/// drift; the Postgres-backed integration run is what proves the real one.
/// </summary>
public sealed class CorpusVocabularyLookupSqlTests
{
    [Fact]
    public void VocabularyPredicate_TranslatesToTextSearchSql()
    {
        var options = new DbContextOptionsBuilder<EquipFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=equipflow;Username=equipflow;Password=equipflow_password",
                npgsql => npgsql.UseVector())
            .Options;
        using var context = new EquipFlowDbContext(options);

        var word = "bake";
        var query = context.DocumentChunks
            .AsNoTracking()
            .Join(
                context.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            .Where(candidate => EF.Functions
                .ToTsVector("english", candidate.Chunk.Content)
                .Matches(EF.Functions.WebSearchToTsQuery("english", word)));

        var sql = query.ToQueryString();

        // The same configuration as ix_document_chunks_content_english_gin, so the lookup is
        // index-backed rather than a scan of every chunk.
        Assert.Contains("to_tsvector('english'", sql);
        Assert.Contains("websearch_to_tsquery('english'", sql);
    }
    [Fact]
    public void NamedDocumentPredicate_TranslatesToTextSearchSql()
    {
        // The named-document pass runs inside the request path and does not fail open, so a
        // predicate the provider cannot translate would break every question that names a code.
        var options = new DbContextOptionsBuilder<EquipFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=equipflow;Username=equipflow;Password=equipflow_password",
                npgsql => npgsql.UseVector())
            .Options;
        using var context = new EquipFlowDbContext(options);

        var ids = new List<Guid> { Guid.NewGuid() };
        var anyOfTerms = "steps or ppe or loto";
        var query = context.DocumentChunks
            .AsNoTracking()
            .Join(
                context.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => candidate.Document.Status == DocumentStatus.Ready)
            .Where(candidate => ids.Contains(candidate.Chunk.DocumentId))
            .Where(candidate => EF.Functions
                .ToTsVector("english", candidate.Chunk.Content)
                .Matches(EF.Functions.WebSearchToTsQuery("english", anyOfTerms)));

        var sql = query.ToQueryString();

        Assert.Contains("websearch_to_tsquery('english'", sql);
        Assert.Contains("= ANY", sql);
    }
    [Fact]
    public void SectionReaderPredicate_OrdersByTheSectionPage()
    {
        // The named-document pass reads a document's sections in the order they are written, and the
        // page number is what orders them. If this stops translating, the sections come back in an
        // arbitrary order and a procedure is handed to the model shuffled.
        var options = new DbContextOptionsBuilder<EquipFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=equipflow;Username=equipflow;Password=equipflow_password",
                npgsql => npgsql.UseVector())
            .Options;
        using var context = new EquipFlowDbContext(options);

        var ids = new List<Guid> { Guid.NewGuid() };
        var query = context.DocumentChunks
            .AsNoTracking()
            .Join(
                context.Documents.AsNoTracking(),
                chunk => chunk.DocumentId,
                document => document.Id,
                (chunk, document) => new { Chunk = chunk, Document = document })
            .Where(candidate => ids.Contains(candidate.Chunk.DocumentId))
            .OrderBy(candidate => candidate.Chunk.Metadata.PageNumber)
            .ThenBy(candidate => candidate.Chunk.Id);

        var sql = query.ToQueryString();

        Assert.Contains("metadata_page_number", sql);
        Assert.Contains("ORDER BY", sql);
    }
}

