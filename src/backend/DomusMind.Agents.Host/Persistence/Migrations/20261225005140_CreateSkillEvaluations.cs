using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Agents.Host.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateSkillEvaluations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "skill_evaluations",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    active_version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    active_sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    verifier_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    verifier_version = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    reach = table.Column<string>(type: "character varying(8)", maxLength: 8, nullable: false),
                    reach_reasons = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    all_pass = table.Column<bool>(type: "boolean", nullable: false),
                    no_worse = table.Column<bool>(type: "boolean", nullable: false),
                    cases = table.Column<string>(type: "text", nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_evaluations", x => x.id);
                    table.CheckConstraint("ck_skill_evaluations_reach", "reach IN ('Small','Wide')");
                    table.ForeignKey(
                        name: "FK_skill_evaluations_skill_versions_active_version_id",
                        column: x => x.active_version_id,
                        principalTable: "skill_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_skill_evaluations_skill_versions_version_id",
                        column: x => x.version_id,
                        principalTable: "skill_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_skill_evaluations_active_version_id",
                table: "skill_evaluations",
                column: "active_version_id");

            migrationBuilder.CreateIndex(
                name: "ix_skill_evaluations_version",
                table: "skill_evaluations",
                columns: new[] { "version_id", "at" });

            // An evaluation is evidence for one exact text: the database refuses a digest that is not the digest of the evaluated
            // version (and of the active version it compared with), any change or delete, and truncation (ADR-0022 decision 9).
            migrationBuilder.Sql("""
                CREATE FUNCTION skill_evaluations_guard() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF NEW.sha256 IS DISTINCT FROM (SELECT sha256 FROM skill_versions WHERE id = NEW.version_id) THEN
                        RAISE EXCEPTION 'skill_evaluations digest is not the digest of the evaluated version';
                    END IF;
                    IF NEW.active_sha256 IS DISTINCT FROM (SELECT sha256 FROM skill_versions WHERE id = NEW.active_version_id) THEN
                        RAISE EXCEPTION 'skill_evaluations active digest is not the digest of the active version';
                    END IF;
                    RETURN NEW;
                END
                $$;
                """);
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_evaluations_digest BEFORE INSERT ON skill_evaluations FOR EACH ROW EXECUTE FUNCTION skill_evaluations_guard();");
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_evaluations_guard BEFORE UPDATE OR DELETE ON skill_evaluations FOR EACH ROW EXECUTE FUNCTION skill_history_guard();");
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_evaluations_truncate BEFORE TRUNCATE ON skill_evaluations FOR EACH STATEMENT EXECUTE FUNCTION skill_history_guard();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TABLE IF EXISTS skill_evaluations; DROP FUNCTION IF EXISTS skill_evaluations_guard();");
        }
    }
}
