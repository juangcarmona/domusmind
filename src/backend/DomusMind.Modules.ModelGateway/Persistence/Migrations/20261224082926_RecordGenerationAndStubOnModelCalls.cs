using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.ModelGateway.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordGenerationAndStubOnModelCalls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "generation",
                schema: "models",
                table: "model_calls",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "is_stub",
                schema: "models",
                table: "model_calls",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "generation",
                schema: "models",
                table: "model_calls");

            migrationBuilder.DropColumn(
                name: "is_stub",
                schema: "models",
                table: "model_calls");
        }
    }
}
