using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace EquipFlow.Infrastructure.Tests.Persistence;

/// <summary>
/// The keyword retriever searches with the english text search configuration, so the GIN index has
/// to be built with the same configuration. These migrations are raw SQL, which the model snapshot
/// cannot describe, so the only way to know the index migration is still discovered by the runtime
/// is to ask the context which migrations it has.
/// </summary>
public sealed class SearchIndexMigrationsTests
{
    [Fact]
    public void Migrations_IncludeTheEnglishContentIndex()
    {
        var options = new DbContextOptionsBuilder<EquipFlowDbContext>()
            .UseNpgsql("Host=localhost;Port=5432;Database=equipflow;Username=equipflow;Password=equipflow_password",
                npgsql => npgsql.UseVector())
            .Options;
        using var context = new EquipFlowDbContext(options);

        var migrations = context.Database.GetMigrations().ToList();

        Assert.Contains("20261216170000_AddEnglishSearchIndex", migrations);
        // The english index migration drops the simple one, so it has to run after it.
        Assert.True(
            migrations.IndexOf("20261216170000_AddEnglishSearchIndex")
                > migrations.IndexOf("20261009061411_AddSearchIndexes"));
    }
}
