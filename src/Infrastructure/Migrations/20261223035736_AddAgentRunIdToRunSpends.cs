using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipFlow.Infrastructure.Migrations
{
    /// <summary>
    /// Records which agent run produced each spend row, so the spend receipt and the run log can be
    /// joined. Additive and nullable: rows written before this column keep working, and a null means
    /// "not recorded", never zero.
    /// </summary>
    public partial class AddAgentRunIdToRunSpends : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AgentRunId",
                table: "RunSpends",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_RunSpends_AgentRunId",
                table: "RunSpends",
                column: "AgentRunId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_RunSpends_AgentRunId",
                table: "RunSpends");

            migrationBuilder.DropColumn(
                name: "AgentRunId",
                table: "RunSpends");
        }
    }
}
