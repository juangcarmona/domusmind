using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class UndoShoppingRequests : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "undo_execution_id",
                table: "telegram_shopping_proposals",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid[]>(
                name: "undo_item_ids",
                table: "telegram_shopping_proposals",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<DateTime[]>(
                name: "undo_item_versions",
                table: "telegram_shopping_proposals",
                type: "timestamp with time zone[]",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "undo_execution_id",
                table: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "undo_item_ids",
                table: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "undo_item_versions",
                table: "telegram_shopping_proposals");
        }
    }
}
