using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramConversationMemory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telegram_conversation_history",
                columns: table => new
                {
                    ExecutionId = table.Column<Guid>(type: "uuid", nullable: false),
                    PairingId = table.Column<Guid>(type: "uuid", nullable: false),
                    Generation = table.Column<long>(type: "bigint", nullable: false),
                    BindingId = table.Column<Guid>(type: "uuid", nullable: false),
                    BindingRevision = table.Column<long>(type: "bigint", nullable: false),
                    MessageId = table.Column<long>(type: "bigint", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    RepliedToBotMessageId = table.Column<long>(type: "bigint", nullable: true),
                    Request = table.Column<string>(type: "text", nullable: false),
                    Answer = table.Column<string>(type: "text", nullable: true),
                    Proposal = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_conversation_history", x => x.ExecutionId);
                    table.ForeignKey(
                        name: "FK_telegram_conversation_history_telegram_pairings_PairingId",
                        column: x => x.PairingId,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "telegram_memory_notices",
                columns: table => new
                {
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    message_id = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_memory_notices", x => x.pairing_id);
                    table.ForeignKey(
                        name: "FK_telegram_memory_notices_telegram_pairings_pairing_id",
                        column: x => x.pairing_id,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "telegram_recent_messages",
                columns: table => new
                {
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    message_id = table.Column<long>(type: "bigint", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    sender_id = table.Column<long>(type: "bigint", nullable: true),
                    sent_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    body = table.Column<string>(type: "text", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_recent_messages", x => new { x.pairing_id, x.message_id });
                    table.ForeignKey(
                        name: "FK_telegram_recent_messages_telegram_pairings_pairing_id",
                        column: x => x.pairing_id,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversation_history_PairingId_Generation_BindingI~",
                table: "telegram_conversation_history",
                columns: new[] { "PairingId", "Generation", "BindingId", "BindingRevision", "MessageId" });
            // Disconnect revokes the existing pairing without deleting its security metadata.
            migrationBuilder.Sql("""
                CREATE FUNCTION clear_revoked_telegram_conversation() RETURNS trigger LANGUAGE plpgsql AS $$
                BEGIN
                    DELETE FROM telegram_recent_messages WHERE pairing_id = NEW.id;
                    DELETE FROM telegram_memory_notices WHERE pairing_id = NEW.id;
                    DELETE FROM telegram_conversation_history WHERE "PairingId" = NEW.id;
                    RETURN NEW;
                END;
                $$;

                CREATE TRIGGER clear_revoked_telegram_conversation
                AFTER UPDATE OF state ON telegram_pairings FOR EACH ROW
                WHEN (OLD.state IS DISTINCT FROM NEW.state AND NEW.state = 'Revoked')
                EXECUTE FUNCTION clear_revoked_telegram_conversation();
                """);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DROP TRIGGER clear_revoked_telegram_conversation ON telegram_pairings;
                DROP FUNCTION clear_revoked_telegram_conversation();
                """);
            migrationBuilder.DropTable(
                name: "telegram_conversation_history");

            migrationBuilder.DropTable(
                name: "telegram_memory_notices");

            migrationBuilder.DropTable(
                name: "telegram_recent_messages");
        }
    }
}
