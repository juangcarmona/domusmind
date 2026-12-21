using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramSharedAgenda : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants");

            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at_utc",
                table: "telegram_read_grants",
                type: "timestamp with time zone",
                nullable: true,
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone");

            migrationBuilder.AddColumn<bool>(
                name: "is_shared_agenda_schedule",
                table: "telegram_publication_jobs",
                type: "boolean",
                nullable: false,
                defaultValue: false);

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

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM telegram_read_grants WHERE expires_at_utc IS NULL)
                        OR EXISTS (SELECT 1 FROM telegram_publication_jobs WHERE is_shared_agenda_schedule) THEN
                        RAISE EXCEPTION 'Shared Agenda history exists. Restore the pre-migration backup instead.';
                    END IF;
                END $$;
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
                name: "is_shared_agenda_schedule",
                table: "telegram_publication_jobs");

            migrationBuilder.AlterColumn<DateTime>(
                name: "expires_at_utc",
                table: "telegram_read_grants",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified),
                oldClrType: typeof(DateTime),
                oldType: "timestamp with time zone",
                oldNullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants",
                column: "pairing_id",
                unique: true,
                filter: "\"revoked_at_utc\" IS NULL");
        }
    }
}
