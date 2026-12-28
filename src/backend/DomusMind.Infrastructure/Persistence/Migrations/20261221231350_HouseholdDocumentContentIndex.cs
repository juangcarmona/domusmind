using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HouseholdDocumentContentIndex : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "household_document_content_index",
                columns: table => new
                {
                    document_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_id = table.Column<Guid>(type: "uuid", nullable: false),
                    file_revision = table.Column<int>(type: "integer", nullable: false),
                    profile = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    text_digest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_revision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    active_source_revision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    operation_id = table.Column<Guid>(type: "uuid", nullable: true),
                    state = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    line_pages = table.Column<int[]>(type: "integer[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_document_content_index", x => x.document_id);
                    table.ForeignKey(
                        name: "FK_household_document_content_index_household_documents_docume~",
                        column: x => x.document_id,
                        principalTable: "household_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_household_document_content_index_family_id_state",
                table: "household_document_content_index",
                columns: new[] { "family_id", "state" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                LOCK TABLE household_document_content_index IN ACCESS EXCLUSIVE MODE;
                DO $$ BEGIN
                    IF EXISTS (SELECT 1 FROM household_document_content_index WHERE state <> 'disabled') THEN
                        RAISE EXCEPTION 'Document index rollback refused: reconcile or withdraw enrolled sources first.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "household_document_content_index");
        }
    }
}
