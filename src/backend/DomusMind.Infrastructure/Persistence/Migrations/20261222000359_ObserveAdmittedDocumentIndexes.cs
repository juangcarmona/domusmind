using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ObserveAdmittedDocumentIndexes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTime>(
                name: "last_observed_at_utc",
                table: "household_document_content_index",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "requires_telegram_search_consent",
                table: "household_document_content_index",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            // Older pilot imports already carry the exact shared file on the document.
            migrationBuilder.Sql("""
                UPDATE household_document_content_index AS item
                SET requires_telegram_search_consent = true
                FROM household_documents AS document
                WHERE document.id = item.document_id AND document.family_id = item.family_id
                  AND document.telegram_share_file_revision_id = item.file_id;
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "last_observed_at_utc",
                table: "household_document_content_index");

            migrationBuilder.DropColumn(
                name: "requires_telegram_search_consent",
                table: "household_document_content_index");
        }
    }
}
