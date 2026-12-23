using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class HouseholdDocumentsPilot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "household_documents",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    title = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    provenance = table.Column<string>(type: "character varying(300)", maxLength: 300, nullable: false),
                    external_url = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: true),
                    creation_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<long>(type: "bigint", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_documents", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "household_document_grants",
                columns: table => new
                {
                    member_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_document_grants", x => new { x.document_id, x.member_id });
                    table.ForeignKey(
                        name: "FK_household_document_grants_household_documents_document_id",
                        column: x => x.document_id,
                        principalTable: "household_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "household_document_revisions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    length = table.Column<long>(type: "bigint", nullable: false),
                    digest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_household_document_revisions", x => x.id);
                    table.ForeignKey(
                        name: "FK_household_document_revisions_household_documents_document_id",
                        column: x => x.document_id,
                        principalTable: "household_documents",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_household_document_grants_member_id",
                table: "household_document_grants",
                column: "member_id");

            migrationBuilder.CreateIndex(
                name: "IX_household_document_revisions_document_id_number",
                table: "household_document_revisions",
                columns: new[] { "document_id", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_household_document_revisions_document_id_request_id",
                table: "household_document_revisions",
                columns: new[] { "document_id", "request_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_household_documents_family_id_owner_id_creation_request_id",
                table: "household_documents",
                columns: new[] { "family_id", "owner_id", "creation_request_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_household_documents_family_id_updated_at_utc",
                table: "household_documents",
                columns: new[] { "family_id", "updated_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "household_document_grants");

            migrationBuilder.DropTable(
                name: "household_document_revisions");

            migrationBuilder.DropTable(
                name: "household_documents");
        }
    }
}
