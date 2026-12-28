using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordTelegramDocumentSearchInvocation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "is_document_search",
                table: "telegram_executions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddCheckConstraint(
                name: "ck_telegram_execution_document_search",
                table: "telegram_executions",
                sql: "NOT is_document_search OR (job_id IS NULL AND binding_id IS NOT NULL AND grant_id = '00000000-0000-0000-0000-000000000000')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_telegram_execution_document_search",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "is_document_search",
                table: "telegram_executions");
        }
    }
}
