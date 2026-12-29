using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRoutineHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "past_periods",
                schema: "tasks",
                table: "routines",
                type: "jsonb",
                nullable: false,
                defaultValue: "[]");

            migrationBuilder.AddColumn<bool>(
                name: "schedule_last_day_of_month",
                schema: "tasks",
                table: "routines",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateOnly>(
                name: "shown_from",
                schema: "tasks",
                table: "routines",
                type: "date",
                nullable: false,
                defaultValue: new DateOnly(1, 1, 1));

            // The days before are unknown, so an existing routine counts from the day on which it was created.
            migrationBuilder.Sql("""UPDATE tasks.routines SET shown_from = ("CreatedAtUtc" AT TIME ZONE 'UTC')::date""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "past_periods",
                schema: "tasks",
                table: "routines");

            migrationBuilder.DropColumn(
                name: "schedule_last_day_of_month",
                schema: "tasks",
                table: "routines");

            migrationBuilder.DropColumn(
                name: "shown_from",
                schema: "tasks",
                table: "routines");
        }
    }
}
