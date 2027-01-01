using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RoutineCalendar : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "occurrence_exceptions",
                schema: "tasks",
                table: "routines",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<DateOnly>(
                name: "schedule_end_date",
                schema: "tasks",
                table: "routines",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "occurrence_exceptions",
                schema: "tasks",
                table: "routines");

            migrationBuilder.DropColumn(
                name: "schedule_end_date",
                schema: "tasks",
                table: "routines");
        }
    }
}
