using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateSettingsAndOperatorNotices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "operator_notices",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    skill = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    audience = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    reach = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    reasons = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_operator_notices", x => x.id);
                    table.CheckConstraint("ck_operator_notices_audience", "audience IN ('family','operator')");
                    table.CheckConstraint("ck_operator_notices_kind", "kind IN ('skill_waiting','skill_auto_activated')");
                    table.CheckConstraint("ck_operator_notices_reach", "reach IN ('Small','Wide')");
                    table.CheckConstraint("ck_operator_notices_sha256", "length(sha256) = 64");
                });

            migrationBuilder.CreateTable(
                name: "settings",
                schema: "platform",
                columns: table => new
                {
                    key = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    value = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_by = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_settings", x => x.key);
                });

            migrationBuilder.CreateIndex(
                name: "ix_operator_notices_created_at",
                schema: "platform",
                table: "operator_notices",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ux_operator_notices_kind_version_sha256",
                schema: "platform",
                table: "operator_notices",
                columns: new[] { "kind", "version_id", "sha256" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "operator_notices",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "settings",
                schema: "platform");
        }
    }
}
