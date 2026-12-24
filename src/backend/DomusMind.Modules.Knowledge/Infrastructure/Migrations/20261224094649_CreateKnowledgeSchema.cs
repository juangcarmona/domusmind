using System;
using Microsoft.EntityFrameworkCore.Migrations;
using NpgsqlTypes;
using Pgvector;

#nullable disable

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreateKnowledgeSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "knowledge");

            migrationBuilder.AlterDatabase()
                .Annotation("Npgsql:PostgresExtension:vector", ",,");

            migrationBuilder.CreateTable(
                name: "handoffs",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    sender = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    recipient = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    objective = table.Column<string>(type: "character varying(2000)", maxLength: 2000, nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    sealed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_handoffs", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "memory_entries",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    type = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    owner = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    audience = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    source_module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    source_record_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    source_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    version = table.Column<int>(type: "integer", nullable: false),
                    accepted_version = table.Column<int>(type: "integer", nullable: true),
                    accepted_by = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    body = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_memory_entries", x => x.id);
                    table.CheckConstraint("ck_memory_entries_state", "state IN ('proposal','accepted','check_again')");
                });

            migrationBuilder.CreateTable(
                name: "reconciliation_state",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<int>(type: "integer", nullable: false),
                    last_applied_sequence = table.Column<long>(type: "bigint", nullable: false),
                    applied_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    database_identity = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_reconciliation_state", x => x.id);
                    table.CheckConstraint("ck_reconciliation_state_single_row", "id = 1");
                    table.CheckConstraint("ck_reconciliation_state_status", "status IN ('pending','applied')");
                });

            migrationBuilder.CreateTable(
                name: "sources",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    owning_module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    current_version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_sources", x => x.id);
                    table.CheckConstraint("ck_sources_state", "state IN ('published','withdrawn','retired')");
                });

            migrationBuilder.CreateTable(
                name: "handoff_entries",
                schema: "knowledge",
                columns: table => new
                {
                    handoff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    entry_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_handoff_entries", x => new { x.handoff_id, x.entry_id });
                    table.ForeignKey(
                        name: "FK_handoff_entries_handoffs_handoff_id",
                        column: x => x.handoff_id,
                        principalSchema: "knowledge",
                        principalTable: "handoffs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "handoff_receipts",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    handoff_id = table.Column<Guid>(type: "uuid", nullable: false),
                    handoff_version = table.Column<int>(type: "integer", nullable: false),
                    recipient = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    acknowledged_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_handoff_receipts", x => x.id);
                    table.ForeignKey(
                        name: "FK_handoff_receipts_handoffs_handoff_id",
                        column: x => x.handoff_id,
                        principalSchema: "knowledge",
                        principalTable: "handoffs",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "passages",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    source_ref = table.Column<Guid>(type: "uuid", nullable: false),
                    version = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    place = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    text = table.Column<string>(type: "text", nullable: false),
                    embedding = table.Column<Vector>(type: "vector(768)", nullable: true),
                    tsv = table.Column<NpgsqlTsVector>(type: "tsvector", nullable: true, computedColumnSql: "to_tsvector('simple'::regconfig, \"text\")", stored: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_passages", x => x.id);
                    table.ForeignKey(
                        name: "FK_passages_sources_source_ref",
                        column: x => x.source_ref,
                        principalSchema: "knowledge",
                        principalTable: "sources",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.InsertData(
                schema: "knowledge",
                table: "reconciliation_state",
                columns: new[] { "id", "applied_at", "database_identity", "last_applied_sequence", "status" },
                values: new object[] { 1, null, null, 0L, "pending" });

            migrationBuilder.CreateIndex(
                name: "ux_handoff_receipts_version_recipient",
                schema: "knowledge",
                table: "handoff_receipts",
                columns: new[] { "handoff_id", "handoff_version", "recipient" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_handoffs_recipient",
                schema: "knowledge",
                table: "handoffs",
                column: "recipient");

            migrationBuilder.CreateIndex(
                name: "ix_memory_entries_expires_at",
                schema: "knowledge",
                table: "memory_entries",
                column: "expires_at");

            migrationBuilder.CreateIndex(
                name: "ix_memory_entries_source",
                schema: "knowledge",
                table: "memory_entries",
                columns: new[] { "source_module", "source_record_id" });

            migrationBuilder.CreateIndex(
                name: "ix_passages_tsv",
                schema: "knowledge",
                table: "passages",
                column: "tsv")
                .Annotation("Npgsql:IndexMethod", "gin");

            migrationBuilder.CreateIndex(
                name: "ux_passages_source_version_ordinal",
                schema: "knowledge",
                table: "passages",
                columns: new[] { "source_ref", "version", "ordinal" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_sources_module_source",
                schema: "knowledge",
                table: "sources",
                columns: new[] { "owning_module", "source_id" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "handoff_entries",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "handoff_receipts",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "memory_entries",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "passages",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "reconciliation_state",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "handoffs",
                schema: "knowledge");

            migrationBuilder.DropTable(
                name: "sources",
                schema: "knowledge");
        }
    }
}
