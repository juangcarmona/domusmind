using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramFamilyActionConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "creates_list",
                table: "telegram_shopping_proposals",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "family_action_authorizer_user_id",
                table: "telegram_pairings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "family_action_consent_generation",
                table: "telegram_pairings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "family_action_consent_revision",
                table: "telegram_pairings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "is_family_action",
                table: "telegram_executions",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "creates_list",
                table: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "family_action_authorizer_user_id",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "family_action_consent_generation",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "family_action_consent_revision",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "is_family_action",
                table: "telegram_executions");
        }
    }
}
