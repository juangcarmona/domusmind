using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramShoppingConfirmation : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "shopping_authorizer_user_id",
                table: "telegram_pairings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "shopping_consent_generation",
                table: "telegram_pairings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "shopping_consent_revision",
                table: "telegram_pairings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<bool>(
                name: "is_shopping_action",
                table: "telegram_executions",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.CreateTable(
                name: "telegram_shopping_proposals",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    origin_execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    chat_id = table.Column<long>(type: "bigint", nullable: false),
                    pairing_generation = table.Column<long>(type: "bigint", nullable: false),
                    consent_revision = table.Column<long>(type: "bigint", nullable: false),
                    stream_epoch = table.Column<long>(type: "bigint", nullable: false),
                    binding_id = table.Column<Guid>(type: "uuid", nullable: false),
                    binding_revision = table.Column<long>(type: "bigint", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    list_id = table.Column<Guid>(type: "uuid", nullable: false),
                    code_digest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    ciphertext = table.Column<byte[]>(type: "bytea", nullable: true),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    decision_execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    added_item_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_shopping_proposals", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_shopping_proposals_code_digest",
                table: "telegram_shopping_proposals",
                column: "code_digest",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_shopping_proposals_expires_at_utc",
                table: "telegram_shopping_proposals",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_shopping_proposals_origin_execution_id",
                table: "telegram_shopping_proposals",
                column: "origin_execution_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_shopping_proposals");

            migrationBuilder.DropColumn(
                name: "shopping_authorizer_user_id",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "shopping_consent_generation",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "shopping_consent_revision",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "is_shopping_action",
                table: "telegram_executions");
        }
    }
}
