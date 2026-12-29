using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddDatedPauseAndRemoveRoutineKind : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "kind",
                schema: "tasks",
                table: "routines");

            migrationBuilder.AddColumn<DateOnly>(
                name: "paused_until",
                schema: "tasks",
                table: "routines",
                type: "date",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "paused_until",
                schema: "tasks",
                table: "routines");

            migrationBuilder.AddColumn<string>(
                name: "kind",
                schema: "tasks",
                table: "routines",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "Scheduled");
        }
    }
}
