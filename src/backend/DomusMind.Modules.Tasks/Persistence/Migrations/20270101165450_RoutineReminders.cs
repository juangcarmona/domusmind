using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoutineReminders : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "schedule_reminder",
                schema: "tasks",
                table: "routines",
                type: "jsonb",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "schedule_reminder",
                schema: "tasks",
                table: "routines");
        }
    }
}
