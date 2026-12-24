using System;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql.EntityFrameworkCore.PostgreSQL.Metadata;

#nullable disable

namespace DomusMind.Modules.Removals.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class CreateRemovalLedger : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "removals");

            migrationBuilder.CreateTable(
                name: "records",
                schema: "removals",
                columns: table => new
                {
                    sequence = table.Column<long>(type: "bigint", nullable: false)
                        .Annotation("Npgsql:ValueGenerationStrategy", NpgsqlValueGenerationStrategy.IdentityAlwaysColumn),
                    source_kind = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    reason_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    removed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    retired = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_records", x => x.sequence);
                    table.CheckConstraint("ck_records_reason_kind", "reason_kind IN ('deleted','restricted','withdrawn','expired','revoked')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_records_source",
                schema: "removals",
                table: "records",
                columns: new[] { "source_kind", "source_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "records",
                schema: "removals");
        }
    }
}
