using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramDurablePublications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_telegram_executions_bot_id_update_id",
                table: "telegram_executions");

            migrationBuilder.AddColumn<Guid>(
                name: "job_id",
                table: "telegram_security_audit",
                type: "uuid",
                nullable: true);

            migrationBuilder.AlterColumn<Guid>(
                name: "binding_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: true,
                oldClrType: typeof(Guid),
                oldType: "uuid");

            migrationBuilder.AddColumn<DateTime>(
                name: "due_at_utc",
                table: "telegram_executions",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "job_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "job_revision",
                table: "telegram_executions",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "retry_count",
                table: "telegram_executions",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<DateOnly>(
                name: "scheduled_local_date",
                table: "telegram_executions",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<TimeOnly>(
                name: "scheduled_local_time",
                table: "telegram_executions",
                type: "time without time zone",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "telegram_publication_jobs",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    created_by_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    authorized_by_user_id = table.Column<Guid>(type: "uuid", nullable: true),
                    name = table.Column<string>(type: "character varying(80)", maxLength: 80, nullable: false),
                    producer = table.Column<string>(type: "character varying(40)", maxLength: 40, nullable: false),
                    resource_ids_json = table.Column<string>(type: "text", nullable: false),
                    time_zone_id = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    at_local = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    quiet_start = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    quiet_end = table.Column<TimeOnly>(type: "time without time zone", nullable: false),
                    state = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    reason = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    enabled_revision = table.Column<long>(type: "bigint", nullable: true),
                    pairing_generation = table.Column<long>(type: "bigint", nullable: false),
                    grant_revision = table.Column<long>(type: "bigint", nullable: false),
                    disclosed_route_revision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    enabled_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    last_scan_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    local_date_fence = table.Column<DateOnly>(type: "date", nullable: true),
                    active_execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    last_execution_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_publication_jobs", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_bot_id_update_id",
                table: "telegram_executions",
                columns: new[] { "bot_id", "update_id" },
                unique: true,
                filter: "\"job_id\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_family_id_job_id_scheduled_local_date_s~",
                table: "telegram_executions",
                columns: new[] { "family_id", "job_id", "scheduled_local_date", "scheduled_local_time" },
                unique: true,
                filter: "\"job_id\" IS NOT NULL");

            migrationBuilder.AddCheckConstraint(
                name: "ck_telegram_execution_job",
                table: "telegram_executions",
                sql: "job_id IS NULL OR (job_revision IS NOT NULL AND scheduled_local_date IS NOT NULL AND scheduled_local_time IS NOT NULL AND binding_id IS NULL)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_telegram_execution_retries",
                table: "telegram_executions",
                sql: "retry_count BETWEEN 0 AND 3");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_publication_jobs_state_family_id",
                table: "telegram_publication_jobs",
                columns: new[] { "state", "family_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_publication_jobs");

            migrationBuilder.DropIndex(
                name: "IX_telegram_executions_bot_id_update_id",
                table: "telegram_executions");

            migrationBuilder.DropIndex(
                name: "IX_telegram_executions_family_id_job_id_scheduled_local_date_s~",
                table: "telegram_executions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_telegram_execution_job",
                table: "telegram_executions");

            migrationBuilder.DropCheckConstraint(
                name: "ck_telegram_execution_retries",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "job_id",
                table: "telegram_security_audit");

            migrationBuilder.DropColumn(
                name: "due_at_utc",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "job_id",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "job_revision",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "retry_count",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "scheduled_local_date",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "scheduled_local_time",
                table: "telegram_executions");

            migrationBuilder.AlterColumn<Guid>(
                name: "binding_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"),
                oldClrType: typeof(Guid),
                oldType: "uuid",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_bot_id_update_id",
                table: "telegram_executions",
                columns: new[] { "bot_id", "update_id" },
                unique: true);
        }
    }
}
