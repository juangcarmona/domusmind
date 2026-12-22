using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ApproveTelegramFamilyPdfIntake : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<int>(
                name: "document_answer_disclosure_revision",
                table: "telegram_pairings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<long>(
                name: "family_knowledge_consent_revision",
                table: "telegram_document_imports",
                type: "bigint",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "document_answer_disclosure_revision",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "family_knowledge_consent_revision",
                table: "telegram_document_imports");
        }
    }
}
