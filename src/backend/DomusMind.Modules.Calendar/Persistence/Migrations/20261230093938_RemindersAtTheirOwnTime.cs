using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Calendar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemindersAtTheirOwnTime : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "own_time_reminders",
                schema: "calendar",
                table: "calendar_events",
                type: "text",
                nullable: false,
                defaultValueSql: "'[]'");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "own_time_reminders",
                schema: "calendar",
                table: "calendar_events");
        }
    }
}
