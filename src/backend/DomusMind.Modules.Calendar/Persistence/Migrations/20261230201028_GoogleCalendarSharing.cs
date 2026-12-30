using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Calendar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class GoogleCalendarSharing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "share_with_household",
                schema: "calendar",
                table: "external_calendar_feeds",
                type: "boolean",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "ux_external_calendar_active_google_account",
                schema: "calendar",
                table: "external_calendar_connections",
                column: "provider_account_id",
                unique: true,
                filter: "provider = 'Google' AND status <> 'Disconnected'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "ux_external_calendar_active_google_account",
                schema: "calendar",
                table: "external_calendar_connections");

            migrationBuilder.DropColumn(
                name: "share_with_household",
                schema: "calendar",
                table: "external_calendar_feeds");
        }
    }
}
