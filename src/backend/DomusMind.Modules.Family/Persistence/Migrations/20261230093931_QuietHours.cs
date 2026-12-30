using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Family.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class QuietHours : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "quiet_hours_end",
                schema: "family",
                table: "families",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(8, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "quiet_hours_start",
                schema: "family",
                table: "families",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(22, 0, 0));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "quiet_hours_end",
                schema: "family",
                table: "families");

            migrationBuilder.DropColumn(
                name: "quiet_hours_start",
                schema: "family",
                table: "families");
        }
    }
}
