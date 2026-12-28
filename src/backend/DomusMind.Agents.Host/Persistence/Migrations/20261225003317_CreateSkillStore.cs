using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Agents.Host.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateSkillStore : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "skill_events",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    version_id = table.Column<Guid>(type: "uuid", nullable: false),
                    from_state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    to_state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    actor_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    actor_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    result_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_events", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "skill_versions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    skill = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    number = table.Column<int>(type: "integer", nullable: false),
                    format = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    content = table.Column<string>(type: "text", nullable: false),
                    sha256 = table.Column<string>(type: "character(64)", fixedLength: true, maxLength: 64, nullable: false),
                    summary = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    proposer_kind = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    proposer_id = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skill_versions", x => x.id);
                    table.CheckConstraint("ck_skill_versions_digest", "sha256 = encode(sha256(convert_to(content, 'UTF8')), 'hex')");
                    table.CheckConstraint("ck_skill_versions_format", "format IN ('markdown','json','yaml')");
                    table.CheckConstraint("ck_skill_versions_number", "number > 0");
                    table.CheckConstraint("ck_skill_versions_size", "char_length(content) BETWEEN 1 AND 16384");
                    table.CheckConstraint("ck_skill_versions_state", "state IN ('PROPOSED','WAITING','ACTIVE','RETIRED','REJECTED')");
                });

            migrationBuilder.CreateTable(
                name: "skills",
                columns: table => new
                {
                    name = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    active_version_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_skills", x => x.name);
                    table.ForeignKey(
                        name: "FK_skills_skill_versions_active_version_id",
                        column: x => x.active_version_id,
                        principalTable: "skill_versions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "ix_skill_events_version",
                table: "skill_events",
                columns: new[] { "version_id", "at" });

            migrationBuilder.CreateIndex(
                name: "ux_skill_versions_one_active",
                table: "skill_versions",
                column: "skill",
                unique: true,
                filter: "state = 'ACTIVE'");

            migrationBuilder.CreateIndex(
                name: "ux_skill_versions_skill_number",
                table: "skill_versions",
                columns: new[] { "skill", "number" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_skills_active_version_id",
                table: "skills",
                column: "active_version_id");

            migrationBuilder.AddForeignKey(
                name: "FK_skill_events_skill_versions_version_id",
                table: "skill_events",
                column: "version_id",
                principalTable: "skill_versions",
                principalColumn: "id",
                onDelete: ReferentialAction.Restrict);

            migrationBuilder.AddForeignKey(
                name: "FK_skill_versions_skills_skill",
                table: "skill_versions",
                column: "skill",
                principalTable: "skills",
                principalColumn: "name",
                onDelete: ReferentialAction.Restrict);

            // The database enforces what the store promises (ADR-0022 decision 9): a version row never changes except its state,
            // along the lifecycle only, and is never deleted; events are append-only; neither table can be truncated.
            migrationBuilder.Sql("""
                CREATE FUNCTION skill_versions_guard() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    IF TG_OP = 'DELETE' THEN
                        RAISE EXCEPTION 'skill_versions rows are immutable and are never deleted';
                    END IF;
                    IF NEW.id IS DISTINCT FROM OLD.id OR NEW.skill IS DISTINCT FROM OLD.skill OR NEW.number IS DISTINCT FROM OLD.number
                       OR NEW.format IS DISTINCT FROM OLD.format OR NEW.content IS DISTINCT FROM OLD.content
                       OR NEW.sha256 IS DISTINCT FROM OLD.sha256 OR NEW.summary IS DISTINCT FROM OLD.summary
                       OR NEW.proposer_kind IS DISTINCT FROM OLD.proposer_kind OR NEW.proposer_id IS DISTINCT FROM OLD.proposer_id
                       OR NEW.created_at IS DISTINCT FROM OLD.created_at THEN
                        RAISE EXCEPTION 'skill_versions content, digest and provenance are immutable';
                    END IF;
                    IF NEW.state <> OLD.state AND (OLD.state, NEW.state) NOT IN (
                        ('PROPOSED','WAITING'), ('PROPOSED','ACTIVE'), ('PROPOSED','REJECTED'),
                        ('WAITING','ACTIVE'), ('WAITING','REJECTED'), ('ACTIVE','RETIRED'), ('RETIRED','ACTIVE')) THEN
                        RAISE EXCEPTION 'skill_versions state move % to % is outside the lifecycle', OLD.state, NEW.state;
                    END IF;
                    RETURN NEW;
                END
                $$;
                """);
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_versions_guard BEFORE UPDATE OR DELETE ON skill_versions FOR EACH ROW EXECUTE FUNCTION skill_versions_guard();");
            migrationBuilder.Sql("""
                CREATE FUNCTION skill_history_guard() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    RAISE EXCEPTION '% is append-only', TG_TABLE_NAME;
                END
                $$;
                """);
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_events_guard BEFORE UPDATE OR DELETE ON skill_events FOR EACH ROW EXECUTE FUNCTION skill_history_guard();");
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_events_truncate BEFORE TRUNCATE ON skill_events FOR EACH STATEMENT EXECUTE FUNCTION skill_history_guard();");
            migrationBuilder.Sql("CREATE TRIGGER trg_skill_versions_truncate BEFORE TRUNCATE ON skill_versions FOR EACH STATEMENT EXECUTE FUNCTION skill_history_guard();");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("DROP TRIGGER IF EXISTS trg_skill_events_truncate ON skill_events; DROP TRIGGER IF EXISTS trg_skill_versions_truncate ON skill_versions; DROP TRIGGER IF EXISTS trg_skill_events_guard ON skill_events; DROP TRIGGER IF EXISTS trg_skill_versions_guard ON skill_versions;");
            migrationBuilder.Sql("DROP FUNCTION IF EXISTS skill_versions_guard(); DROP FUNCTION IF EXISTS skill_history_guard();");
            migrationBuilder.DropForeignKey(
                name: "FK_skills_skill_versions_active_version_id",
                table: "skills");

            migrationBuilder.DropTable(
                name: "skill_events");

            migrationBuilder.DropTable(
                name: "skill_versions");

            migrationBuilder.DropTable(
                name: "skills");
        }
    }
}
