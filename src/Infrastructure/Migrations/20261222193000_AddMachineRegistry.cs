using EquipFlow.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace EquipFlow.Infrastructure.Migrations
{
    /// <summary>
    /// Turns the equipment table into the machine registry: what kind of machine it is, and who
    /// added it when. Existing rows keep working; the three columns are nullable.
    /// </summary>
    [DbContext(typeof(EquipFlowDbContext))]
    [Migration("20261222193000_AddMachineRegistry")]
    public partial class AddMachineRegistry : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "DisplayName",
                table: "equipment",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "Type",
                table: "equipment",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "RegisteredAtUtc",
                table: "equipment",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "RegisteredByUserId",
                table: "equipment",
                type: "character varying(100)",
                maxLength: 100,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_equipment_Name",
                table: "equipment",
                column: "Name",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_equipment_Name",
                table: "equipment");

            migrationBuilder.DropColumn(name: "DisplayName", table: "equipment");
            migrationBuilder.DropColumn(name: "Type", table: "equipment");
            migrationBuilder.DropColumn(name: "RegisteredAtUtc", table: "equipment");
            migrationBuilder.DropColumn(name: "RegisteredByUserId", table: "equipment");
        }
    }
}
