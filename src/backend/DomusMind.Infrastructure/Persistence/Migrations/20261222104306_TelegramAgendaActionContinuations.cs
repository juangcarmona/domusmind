using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramAgendaActionContinuations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.RenameColumn(
                name: "creates_list",
                table: "telegram_shopping_proposals",
                newName: "is_family_action");

            migrationBuilder.AddColumn<Guid>(
                name: "created_plan_id",
                table: "telegram_shopping_proposals",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "family_action_disclosure_revision",
                table: "telegram_pairings",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<Guid>(
                name: "family_time_prompt_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "is_family_time_prompt",
                table: "telegram_executions",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_plan_id",
                table: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "family_action_disclosure_revision",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "family_time_prompt_id",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "is_family_time_prompt",
                table: "telegram_executions");

            migrationBuilder.RenameColumn(
                name: "is_family_action",
                table: "telegram_shopping_proposals",
                newName: "creates_list");
        }
    }
}
