using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RetryAMissedSummary : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "retry_date",
                table: "telegram_publication_jobs",
                type: "date",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "retry_requested_at_utc",
                table: "telegram_publication_jobs",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "retry_date",
                table: "telegram_publication_jobs");

            migrationBuilder.DropColumn(
                name: "retry_requested_at_utc",
                table: "telegram_publication_jobs");
        }
    }
}
