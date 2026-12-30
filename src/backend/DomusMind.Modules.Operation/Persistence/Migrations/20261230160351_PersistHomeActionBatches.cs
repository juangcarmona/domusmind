using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersistHomeActionBatches : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Batch",
                schema: "operation",
                table: "home_action_offers",
                type: "jsonb",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "BatchOutcome",
                schema: "operation",
                table: "home_action_offers",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Batch",
                schema: "operation",
                table: "home_action_offers");

            migrationBuilder.DropColumn(
                name: "BatchOutcome",
                schema: "operation",
                table: "home_action_offers");
        }
    }
}
