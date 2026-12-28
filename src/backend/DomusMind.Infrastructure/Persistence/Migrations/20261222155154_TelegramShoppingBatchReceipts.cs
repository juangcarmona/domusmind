using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramShoppingBatchReceipts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid[]>(
                name: "shopping_item_ids",
                table: "telegram_shopping_proposals",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "shopping_result",
                table: "telegram_shopping_proposals",
                type: "character varying(16)",
                maxLength: 16,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "shopping_item_ids",
                table: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "shopping_result",
                table: "telegram_shopping_proposals");
        }
    }
}
