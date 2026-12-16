using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipFlow.Infrastructure.Migrations
{
    /// <summary>
    /// The keyword retriever searches with the english text search configuration now, so the GIN
    /// index has to be built with the same configuration. An index built on
    /// <c>to_tsvector('simple', "Content")</c> cannot serve an english query, and without this the
    /// retriever still returns the right rows but scans the chunk table to do it.
    /// </summary>
    [DbContext(typeof(EquipFlowDbContext))]
    [Migration("20261216170000_AddEnglishSearchIndex")]
    public partial class AddEnglishSearchIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS ix_document_chunks_content_english_gin ON document_chunks USING gin (to_tsvector('english', \"Content\"));");
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_document_chunks_content_gin;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP INDEX IF EXISTS ix_document_chunks_content_english_gin;");
            migrationBuilder.Sql(
                "CREATE INDEX IF NOT EXISTS ix_document_chunks_content_gin ON document_chunks USING gin (to_tsvector('simple', \"Content\"));");
        }
    }
}
