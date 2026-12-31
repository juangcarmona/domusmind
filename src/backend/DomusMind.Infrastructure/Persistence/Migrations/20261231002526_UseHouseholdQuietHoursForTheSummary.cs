using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UseHouseholdQuietHoursForTheSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "quiet_end",
                table: "telegram_publication_jobs");

            migrationBuilder.DropColumn(
                name: "quiet_start",
                table: "telegram_publication_jobs");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly>(
                name: "quiet_end",
                table: "telegram_publication_jobs",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(8, 0, 0));

            migrationBuilder.AddColumn<TimeOnly>(
                name: "quiet_start",
                table: "telegram_publication_jobs",
                type: "time without time zone",
                nullable: false,
                defaultValue: new TimeOnly(22, 0, 0));
        }
    }
}
