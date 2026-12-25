using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddWorkTriggers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "work_triggers",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    household_id = table.Column<Guid>(type: "uuid", nullable: false),
                    job = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_module = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    source_record_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    at_local = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    time_zone_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    definition_revision = table.Column<long>(type: "bigint", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    previous_owner_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_granted = table.Column<bool>(type: "boolean", nullable: false),
                    execution_granted = table.Column<bool>(type: "boolean", nullable: false),
                    publication_granted = table.Column<bool>(type: "boolean", nullable: false),
                    local_date_fence = table.Column<DateOnly>(type: "date", nullable: true),
                    enabled_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    summarised_version = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    created_by = table.Column<Guid>(type: "uuid", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_triggers", x => x.id);
                    table.CheckConstraint("ck_work_triggers_state", "state IN ('disabled','enabled','paused','removed')");
                });

            migrationBuilder.CreateTable(
                name: "trigger_occurrences",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    trigger_id = table.Column<Guid>(type: "uuid", nullable: false),
                    household_id = table.Column<Guid>(type: "uuid", nullable: false),
                    origin = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    key = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    local_date = table.Column<DateOnly>(type: "date", nullable: true),
                    due_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    status = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    result = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: true),
                    cause = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    definition_revision = table.Column<long>(type: "bigint", nullable: false),
                    requested_by = table.Column<Guid>(type: "uuid", nullable: true),
                    retry_of = table.Column<Guid>(type: "uuid", nullable: true),
                    source_granted = table.Column<bool>(type: "boolean", nullable: false),
                    execution_granted = table.Column<bool>(type: "boolean", nullable: false),
                    publication_granted = table.Column<bool>(type: "boolean", nullable: false),
                    work_item_id = table.Column<Guid>(type: "uuid", nullable: true),
                    source_version = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    draft = table.Column<string>(type: "text", nullable: true),
                    delivery = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    delivery_cause = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    updated_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    completed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_trigger_occurrences", x => x.id);
                    table.CheckConstraint("ck_trigger_occurrences_delivery", "delivery IN ('none','claimed','delivered','failed','uncertain')");
                    table.CheckConstraint("ck_trigger_occurrences_origin", "origin IN ('scheduled','manual','retry')");
                    table.CheckConstraint("ck_trigger_occurrences_status", "status IN ('pending','running','completed','did_not_run','skipped')");
                    table.ForeignKey(
                        name: "FK_trigger_occurrences_work_triggers_trigger_id",
                        column: x => x.trigger_id,
                        principalSchema: "platform",
                        principalTable: "work_triggers",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "ix_trigger_occurrences_household_status",
                schema: "platform",
                table: "trigger_occurrences",
                columns: new[] { "household_id", "status" });

            migrationBuilder.CreateIndex(
                name: "ux_trigger_occurrences_one_active",
                schema: "platform",
                table: "trigger_occurrences",
                column: "trigger_id",
                unique: true,
                filter: "status IN ('pending','running')");

            migrationBuilder.CreateIndex(
                name: "ux_trigger_occurrences_trigger_key",
                schema: "platform",
                table: "trigger_occurrences",
                columns: new[] { "trigger_id", "key" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ix_work_triggers_household_state",
                schema: "platform",
                table: "work_triggers",
                columns: new[] { "household_id", "state" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "trigger_occurrences",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "work_triggers",
                schema: "platform");
        }
    }
}
