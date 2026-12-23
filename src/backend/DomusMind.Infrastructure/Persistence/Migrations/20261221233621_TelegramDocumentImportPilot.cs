using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramDocumentImportPilot : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "telegram_group_search_allowed",
                table: "household_documents",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "telegram_pairing_generation",
                table: "household_documents",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "telegram_pairing_id",
                table: "household_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "telegram_share_file_revision_id",
                table: "household_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "telegram_document_imports",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_request_id = table.Column<Guid>(type: "uuid", nullable: false),
                    process_owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    document_id = table.Column<Guid>(type: "uuid", nullable: true),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    binding_id = table.Column<Guid>(type: "uuid", nullable: false),
                    roster_binding_ids = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    update_id = table.Column<long>(type: "bigint", nullable: false),
                    chat_id = table.Column<long>(type: "bigint", nullable: false),
                    source_message_id = table.Column<long>(type: "bigint", nullable: false),
                    bytes = table.Column<long>(type: "bigint", nullable: false),
                    pairing_generation = table.Column<long>(type: "bigint", nullable: false),
                    binding_revision = table.Column<long>(type: "bigint", nullable: false),
                    stream_epoch = table.Column<long>(type: "bigint", nullable: false),
                    share_with_family = table.Column<bool>(type: "boolean", nullable: false),
                    allow_group_search = table.Column<bool>(type: "boolean", nullable: false),
                    captured_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    save_lease_until_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    save_attempts = table.Column<int>(type: "integer", nullable: false),
                    payload = table.Column<byte[]>(type: "bytea", nullable: true),
                    state = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    index_state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_document_imports", x => x.id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_document_imports_bot_id_chat_id_source_message_id",
                table: "telegram_document_imports",
                columns: new[] { "bot_id", "chat_id", "source_message_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_document_imports_bot_id_update_id",
                table: "telegram_document_imports",
                columns: new[] { "bot_id", "update_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_document_imports_expires_at_utc",
                table: "telegram_document_imports",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_document_imports_family_id_user_id_expires_at_utc",
                table: "telegram_document_imports",
                columns: new[] { "family_id", "user_id", "expires_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_document_imports_process_owner_id_state_captured_a~",
                table: "telegram_document_imports",
                columns: new[] { "process_owner_id", "state", "captured_at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_document_imports");

            migrationBuilder.DropColumn(
                name: "telegram_group_search_allowed",
                table: "household_documents");

            migrationBuilder.DropColumn(
                name: "telegram_pairing_generation",
                table: "household_documents");

            migrationBuilder.DropColumn(
                name: "telegram_pairing_id",
                table: "household_documents");

            migrationBuilder.DropColumn(
                name: "telegram_share_file_revision_id",
                table: "household_documents");
        }
    }
}
