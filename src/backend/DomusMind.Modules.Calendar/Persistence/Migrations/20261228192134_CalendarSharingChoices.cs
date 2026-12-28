using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Calendar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CalendarSharingChoices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "default_sharing_label",
                schema: "calendar",
                table: "external_calendar_feeds",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sharing_override_label",
                schema: "calendar",
                table: "external_calendar_entries",
                type: "character varying(120)",
                maxLength: 120,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "sharing_override_mode",
                schema: "calendar",
                table: "external_calendar_entries",
                type: "character varying(10)",
                maxLength: 10,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "default_sharing_label",
                schema: "calendar",
                table: "external_calendar_feeds");

            migrationBuilder.DropColumn(
                name: "sharing_override_label",
                schema: "calendar",
                table: "external_calendar_entries");

            migrationBuilder.DropColumn(
                name: "sharing_override_mode",
                schema: "calendar",
                table: "external_calendar_entries");
        }
    }
}
