using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class KeepOneTelegramDecision : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // A temporary permission ends here instead of becoming permanent when its expiry goes, and only the daily summary keeps its schedule.
            migrationBuilder.Sql("""
                UPDATE telegram_read_grants SET revoked_at_utc = now(), revision = revision + 1
                WHERE expires_at_utc IS NOT NULL AND revoked_at_utc IS NULL;
                DELETE FROM telegram_publication_jobs WHERE NOT is_shared_agenda_schedule;
                """);

            migrationBuilder.DropIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants");

            migrationBuilder.DropIndex(
                name: "IX_telegram_read_grants_shared_agenda",
                table: "telegram_read_grants");

            migrationBuilder.DropIndex(
                name: "IX_telegram_publication_jobs_pairing_id",
                table: "telegram_publication_jobs");

            migrationBuilder.DropColumn(
                name: "disclosed_herd_revision",
                table: "telegram_read_grants");

            migrationBuilder.DropColumn(
                name: "expires_at_utc",
                table: "telegram_read_grants");

            migrationBuilder.DropColumn(
                name: "resource_ids_json",
                table: "telegram_read_grants");

            migrationBuilder.DropColumn(
                name: "is_shared_agenda_schedule",
                table: "telegram_publication_jobs");

            migrationBuilder.DropColumn(
                name: "resource_ids_json",
                table: "telegram_publication_jobs");

            migrationBuilder.DropColumn(
                name: "specialist_execution_id",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "specialist_model",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "specialist_source",
                table: "telegram_executions");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants",
                column: "pairing_id",
                unique: true,
                filter: "revoked_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_publication_jobs_pairing_id",
                table: "telegram_publication_jobs",
                column: "pairing_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants");

            migrationBuilder.DropIndex(
                name: "IX_telegram_publication_jobs_pairing_id",
                table: "telegram_publication_jobs");

            migrationBuilder.AddColumn<string>(
                name: "disclosed_herd_revision",
                table: "telegram_read_grants",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "expires_at_utc",
                table: "telegram_read_grants",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "resource_ids_json",
                table: "telegram_read_grants",
                type: "text",
                nullable: false,
                defaultValue: "[\"*\"]");

            migrationBuilder.AddColumn<bool>(
                name: "is_shared_agenda_schedule",
                table: "telegram_publication_jobs",
                type: "boolean",
                nullable: false,
                defaultValue: true);

            migrationBuilder.AddColumn<string>(
                name: "resource_ids_json",
                table: "telegram_publication_jobs",
                type: "text",
                nullable: false,
                defaultValue: "[\"*\"]");

            migrationBuilder.AddColumn<Guid>(
                name: "specialist_execution_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialist_model",
                table: "telegram_executions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialist_source",
                table: "telegram_executions",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants",
                column: "pairing_id",
                unique: true,
                filter: "revoked_at_utc IS NULL AND expires_at_utc IS NOT NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_read_grants_shared_agenda",
                table: "telegram_read_grants",
                column: "pairing_id",
                unique: true,
                filter: "revoked_at_utc IS NULL AND expires_at_utc IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_publication_jobs_pairing_id",
                table: "telegram_publication_jobs",
                column: "pairing_id",
                unique: true,
                filter: "is_shared_agenda_schedule");
        }
    }
}
