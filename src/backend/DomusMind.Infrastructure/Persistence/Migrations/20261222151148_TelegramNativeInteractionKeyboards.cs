using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramNativeInteractionKeyboards : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<byte[]>(
                name: "keyboard_ciphertext",
                table: "telegram_delivery_parts",
                type: "bytea",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "keyboard_expires_at_utc",
                table: "telegram_delivery_parts",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTime>(
                name: "keyboard_retirement_attempted_at_utc",
                table: "telegram_delivery_parts",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "keyboard_ciphertext",
                table: "telegram_delivery_parts");

            migrationBuilder.DropColumn(
                name: "keyboard_expires_at_utc",
                table: "telegram_delivery_parts");

            migrationBuilder.DropColumn(
                name: "keyboard_retirement_attempted_at_utc",
                table: "telegram_delivery_parts");
        }
    }
}
