using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class DocumentSynopses : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "household_document_synopses",
                columns: table => new
                {
                    FileId = table.Column<Guid>(type: "uuid", nullable: false),
                    DocumentId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    FileRevision = table.Column<int>(type: "integer", nullable: false),
                    State = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    Source = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    Text = table.Column<string>(type: "character varying(240)", maxLength: 240, nullable: true),
                    Profile = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: true),
                    GeneratedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    Version = table.Column<long>(type: "bigint", nullable: false),
                    Attempts = table.Column<int>(type: "integer", nullable: false),
                    NextAttemptAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_document_synopses", x => x.FileId);
                    table.ForeignKey(
                        name: "FK_household_document_synopses_household_documents_DocumentId",
                        column: x => x.DocumentId,
                        principalTable: "household_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_household_document_synopses_DocumentId",
                table: "household_document_synopses",
                column: "DocumentId");

            migrationBuilder.CreateIndex(
                name: "IX_household_document_synopses_State_NextAttemptAtUtc",
                table: "household_document_synopses",
                columns: new[] { "State", "NextAttemptAtUtc" });
            // Enqueue current family originals; existing private files are not implicitly enrolled.
            migrationBuilder.Sql("""
                INSERT INTO household_document_synopses
                    ("FileId", "DocumentId", "FamilyId", "FileRevision", "State", "Source", "Version", "Attempts", "NextAttemptAtUtc")
                SELECT r.id, d.id, d.family_id, r.number, 'pending', 'automatic', 1, 0, CURRENT_TIMESTAMP
                FROM household_documents d
                JOIN household_document_revisions r ON r.document_id = d.id
                WHERE d.is_family_document AND d.deleted_at_utc IS NULL AND d.external_url IS NULL
                  AND r.number = (SELECT MAX(last.number) FROM household_document_revisions last WHERE last.document_id = d.id)
                ON CONFLICT ("FileId") DO NOTHING;
                """);

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "household_document_synopses");
        }
    }
}
