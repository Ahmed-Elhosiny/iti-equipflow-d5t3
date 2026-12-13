using EquipFlow.Domain;
using EquipFlow.Domain.Budget;
using EquipFlow.Domain.Budget.ValueObjects;
using EquipFlow.Domain.Entities;
using EquipFlow.Domain.Enums;
using EquipFlow.Domain.ValueObjects;
using EquipFlow.Application.Ports;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Npgsql;
using System.Data;
using EquipFlow.Application.Features.Documents.Commands.IngestDocument;
using EquipFlow.Application.Options;
using Microsoft.Extensions.Options;

namespace EquipFlow.Infrastructure.Persistence;

public class DatabaseSeeder
{
    private readonly EquipFlowDbContext _context;
    private readonly ITextChunker _chunker;
    private readonly IEmbeddingPort _embeddingPort;
    private readonly ILogger<DatabaseSeeder> _logger;
    private readonly IOptions<CostGovernorOptions> _costGovernorOptions;


    public DatabaseSeeder(
        EquipFlowDbContext context, 
        ITextChunker chunker,
        IEmbeddingPort embeddingPort,
        IOptions<CostGovernorOptions> costGovernorOptions,
        ILogger<DatabaseSeeder> logger)
    {
        _context = context;
        _chunker = chunker;
        _embeddingPort = embeddingPort;
        _logger = logger;
        _costGovernorOptions = costGovernorOptions;
    }

    public async Task MigrateAndSeedAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Running database migrations...");
        await _context.Database.MigrateAsync(cancellationToken);

        // CRITICAL FIX: Ensure the pgvector extension is enabled in the newly created database.
        _logger.LogInformation("Ensuring pgvector extension is enabled...");
        await _context.Database.ExecuteSqlRawAsync("CREATE EXTENSION IF NOT EXISTS vector;", cancellationToken);

        // >>> ADD THIS BLOCK: Reload Npgsql type mappings <<<
        // Npgsql caches DB schema on first connect. We must reload it so it recognizes the new 'vector' type.
        var dbConnection = _context.Database.GetDbConnection();
        if (dbConnection is NpgsqlConnection npgsqlConn)
        {
            if (dbConnection.State != ConnectionState.Open)
                await dbConnection.OpenAsync(cancellationToken);
            await npgsqlConn.ReloadTypesAsync();
        }
        // >>> END ADD BLOCK <<<

        _logger.LogInformation("Seeding database...");
        await SeedAsync(cancellationToken);
    }

    public async Task SeedAsync(CancellationToken cancellationToken = default)
    {
        _logger.LogInformation("Starting database seeding...");

        await SeedUsersAsync(cancellationToken);
        await SeedEquipmentsAsync(cancellationToken);
        await SeedUserBudgetsAsync(cancellationToken);
        await SeedDocumentsAsync(cancellationToken);

        _logger.LogInformation("Database seeding completed.");
    }

    private async Task SeedEquipmentsAsync(CancellationToken cancellationToken)
    {
        var existingEquipments = await _context.Equipments.ToListAsync(cancellationToken);

        var lineMap = new Dictionary<string, string>
        {
            { "P-101", "Line-1" }, { "M-101", "Line-1" }, { "C-101", "Line-1" }, { "CV-101", "Line-1" },
            { "P-201", "Line-2" }, { "M-201", "Line-2" }, { "C-201", "Line-2" }, { "CV-201", "Line-2" },
            { "P-301", "Line-3" }, { "M-301", "Line-3" }, { "C-301", "Line-3" }, { "CV-301", "Line-3" }
        };

        if (!existingEquipments.Any())
        {
            var equipments = new List<Equipment>
            {
                new Equipment { Name = "P-101", SerialNumber = "SN-P-101-001", Line = "Line-1" },
                new Equipment { Name = "M-101", SerialNumber = "SN-M-101-002", Line = "Line-1" },
                new Equipment { Name = "C-101", SerialNumber = "SN-C-101-003", Line = "Line-1" },
                new Equipment { Name = "CV-101", SerialNumber = "SN-CV-101-004", Line = "Line-1" },
                
                new Equipment { Name = "P-201", SerialNumber = "SN-P-201-005", Line = "Line-2" },
                new Equipment { Name = "M-201", SerialNumber = "SN-M-201-006", Line = "Line-2" },
                new Equipment { Name = "C-201", SerialNumber = "SN-C-201-007", Line = "Line-2" },
                new Equipment { Name = "CV-201", SerialNumber = "SN-CV-201-008", Line = "Line-2" },
                
                new Equipment { Name = "P-301", SerialNumber = "SN-P-301-009", Line = "Line-3" },
                new Equipment { Name = "M-301", SerialNumber = "SN-M-301-010", Line = "Line-3" },
                new Equipment { Name = "C-301", SerialNumber = "SN-C-301-011", Line = "Line-3" },
                new Equipment { Name = "CV-301", SerialNumber = "SN-CV-301-012", Line = "Line-3" }
            };

            _context.Equipments.AddRange(equipments);
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Seeded 12 Equipments across 3 production lines.");
            return;
        }

        bool updated = false;
        foreach (var eq in existingEquipments)
        {
            if (string.IsNullOrEmpty(eq.Line) && lineMap.TryGetValue(eq.Name, out var line))
            {
                eq.Line = line;
                updated = true;
            }
        }

        if (updated)
        {
            await _context.SaveChangesAsync(cancellationToken);
            _logger.LogInformation("Updated existing Equipments with production lines.");
        }
        else
        {
            _logger.LogInformation("Equipments already seeded and updated.");
        }
    }

    private async Task SeedUserBudgetsAsync(CancellationToken cancellationToken)
    {
        if (await _context.UserBudgets.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("UserBudgets already seeded.");
            return;
        }

        var technicianId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var engineerId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var managerId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var supervisorId = Guid.Parse("00000000-0000-0000-0000-000000000004");

        // FIX: Calculate seeded USD budget based on the configured token budget.
        // Baseline assumption: $1.00 USD per 1,000 tokens.
        var tokens = _costGovernorOptions.Value.DefaultMonthlyTokenBudget;
        var budgetUsd = (tokens / 1000m) * 1.00m;
        if (budgetUsd <= 0) budgetUsd = 0.0001m; // Prevent zero/negative budgets

        var budgets = new List<UserBudget>
        {
            new UserBudget(technicianId, Money.FromDecimal(budgetUsd)),
            new UserBudget(engineerId, Money.FromDecimal(budgetUsd)),
            new UserBudget(managerId, Money.FromDecimal(budgetUsd)),
            new UserBudget(supervisorId, Money.FromDecimal(budgetUsd))
        };

        _context.UserBudgets.AddRange(budgets);
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded 4 User Budgets with {BudgetUsd} USD each (derived from {Tokens} tokens).", budgetUsd, tokens);
    }

    private async Task SeedDocumentsAsync(CancellationToken cancellationToken)
    {
        if (await _context.Documents.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Document corpus already seeded.");
            return;
        }

        var corpus = SeedDocumentLoader.Load();
        _logger.LogInformation(
            "Seeding document corpus from {Count} plant documents (embedded markdown)...",
            corpus.Count);

        var totalChunks = 0;

        foreach (var seedDocument in corpus)
        {
            var documentMetadata = new DocumentMetadata(
                Source: seedDocument.Source,
                Section: "General",
                PageNumber: 1,
                Version: seedDocument.Version,
                Format: seedDocument.Format);

            var document = new Document(seedDocument.Title, seedDocument.Type, documentMetadata);
            document.MarkAsProcessing();

            var chunks = _chunker.ChunkText(seedDocument.Body);
            if (chunks.Count == 0)
            {
                throw new InvalidOperationException(
                    $"Seed document '{seedDocument.Title}' produced no chunks. Check that its body is not empty.");
            }

            var chunkTexts = chunks.Select(chunk => chunk.Text).ToList();

            _logger.LogInformation(
                "Generating embeddings for {Title} ({Count} chunks)...",
                seedDocument.Title,
                chunks.Count);

            var embeddings = await _embeddingPort.GenerateEmbeddingsAsync(chunkTexts, cancellationToken);

            if (embeddings.Length != chunks.Count)
            {
                throw new InvalidOperationException(
                    $"Embedding count mismatch for '{seedDocument.Title}': expected {chunks.Count}, got {embeddings.Length}.");
            }

            // Page numbers follow the document structure: the title block is page 1 and every new
            // markdown section starts a new page. This keeps the citation page stable and truthful.
            var pageNumber = 1;
            string? previousSection = null;

            for (var index = 0; index < chunks.Count; index++)
            {
                var chunkResult = chunks[index];
                var section = chunkResult.Section ?? "General";

                if (previousSection is not null
                    && !string.Equals(section, previousSection, StringComparison.Ordinal))
                {
                    pageNumber++;
                }

                previousSection = section;

                var chunkMetadata = new DocumentMetadata(
                    Source: seedDocument.Source,
                    Section: section,
                    PageNumber: pageNumber,
                    Version: seedDocument.Version,
                    Format: seedDocument.Format);

                var chunk = new DocumentChunk(
                    document.Id,
                    chunkResult.Text,
                    chunkMetadata,
                    chunkResult.Text.Split(' ', StringSplitOptions.RemoveEmptyEntries).Length,
                    seedDocument.EquipmentId,
                    seedDocument.ProductionLine);

                chunk.SetEmbedding(embeddings[index]);
                document.AddChunk(chunk);
            }

            // Same content hash the ingestion pipeline computes, so a re-ingested copy of the
            // same document is recognised as a duplicate (FR-010).
            document.SetContentHash(DocumentContentHasher.ComputeHash(seedDocument.Body));
            document.MarkAsReady();

            _context.Documents.Add(document);

            totalChunks += chunks.Count;
            await _context.SaveChangesAsync(cancellationToken);

            _logger.LogInformation(
                "Seeded {Title} as {Type} on {Equipment} ({Line}) with {Count} chunks.",
                seedDocument.Title,
                seedDocument.Type,
                seedDocument.EquipmentId ?? "plant-wide",
                seedDocument.ProductionLine ?? "all lines",
                chunks.Count);
        }

        _logger.LogInformation(
            "Successfully seeded {Documents} documents and {Chunks} chunks into the corpus.",
            corpus.Count,
            totalChunks);
    }

        private async Task SeedUsersAsync(CancellationToken cancellationToken)
    {
        if (await _context.Users.AnyAsync(cancellationToken))
        {
            _logger.LogInformation("Users already seeded.");
            return;
        }

        var users = new List<User>
        {
            new User(Guid.Parse("00000000-0000-0000-0000-000000000001"), "technician", PasswordHasher.Hash("password"), "Technician"),
            new User(Guid.Parse("00000000-0000-0000-0000-000000000002"), "engineer", PasswordHasher.Hash("password"), "Engineer"),
            new User(Guid.Parse("00000000-0000-0000-0000-000000000003"), "manager", PasswordHasher.Hash("password"), "Manager"),
            new User(Guid.Parse("00000000-0000-0000-0000-000000000004"), "supervisor", PasswordHasher.Hash("password"), "Supervisor")
        };

        _context.Users.AddRange(users);
        await _context.SaveChangesAsync(cancellationToken);
        _logger.LogInformation("Seeded 4 Users with PBKDF2 hashed passwords.");
    }
}