using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramMemberHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropForeignKey(
                name: "FK_telegram_conversation_history_telegram_pairings_PairingId",
                table: "telegram_conversation_history");

            migrationBuilder.AddColumn<Guid[]>(
                name: "DisclosedChildren",
                table: "telegram_memory_notices",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "AllowEarlierOwnTurns",
                table: "telegram_identity_bindings",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<long>(
                name: "history_start_generation",
                table: "telegram_identity_bindings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "AuthorPersonId",
                table: "telegram_conversation_history",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "BotId",
                table: "telegram_conversation_history",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<long>(
                name: "ChatId",
                table: "telegram_conversation_history",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);

            migrationBuilder.AddColumn<Guid[]>(
                name: "DisclosedChildren",
                table: "telegram_conversation_history",
                type: "uuid[]",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "FamilyId",
                table: "telegram_conversation_history",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.CreateTable(
                name: "telegram_disconnected_conversations",
                columns: table => new
                {
                    PairingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    DisconnectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MemberIds = table.Column<Guid[]>(type: "uuid[]", nullable: false),
                    CompleteRoster = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_disconnected_conversations", x => x.PairingId);
                });

            migrationBuilder.Sql("""
                DROP TRIGGER clear_revoked_telegram_conversation ON telegram_pairings;
                DROP FUNCTION clear_revoked_telegram_conversation();
                """);
            migrationBuilder.Sql("""
                UPDATE telegram_conversation_history t
                SET "FamilyId" = p.family_id, "BotId" = p.bot_id, "ChatId" = p.chat_id,
                    "AuthorPersonId" = (SELECT b.person_id FROM telegram_identity_bindings b
                        WHERE b.id = t."BindingId" AND b.pairing_id = p.id AND b.family_id = p.family_id)
                FROM telegram_pairings p WHERE p.id = t."PairingId";
                """);
            migrationBuilder.Sql("""
                INSERT INTO telegram_disconnected_conversations
                    ("PairingId", "FamilyId", "Revision", "DisconnectedAtUtc", "MemberIds", "CompleteRoster")
                SELECT p.id, p.family_id, p.revision, p.revoked_at_utc, array_agg(b.person_id ORDER BY b.id), true
                FROM telegram_pairings p
                JOIN telegram_identity_bindings b ON b.pairing_id = p.id AND b.family_id = p.family_id
                    AND b.revoked_at_utc = p.revoked_at_utc
                    AND p.attested_binding_ids::jsonb ? b.id::text
                WHERE p.state = 'Revoked' AND p.attested_at_utc IS NOT NULL AND p.revoked_at_utc IS NOT NULL
                    AND (EXISTS (SELECT 1 FROM telegram_conversation_history t WHERE t."PairingId" = p.id)
                        OR EXISTS (SELECT 1 FROM telegram_recent_messages r WHERE r.pairing_id = p.id))
                GROUP BY p.id
                HAVING count(*) = jsonb_array_length(p.attested_binding_ids::jsonb);
                """);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_conversation_history_FamilyId_BotId_ChatId",
                table: "telegram_conversation_history",
                columns: new[] { "FamilyId", "BotId", "ChatId" });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_disconnected_conversations_FamilyId",
                table: "telegram_disconnected_conversations",
                column: "FamilyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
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

            migrationBuilder.DropTable(
                name: "telegram_disconnected_conversations");

            migrationBuilder.DropIndex(
                name: "IX_telegram_conversation_history_FamilyId_BotId_ChatId",
                table: "telegram_conversation_history");

            migrationBuilder.DropColumn(
                name: "DisclosedChildren",
                table: "telegram_memory_notices");

            migrationBuilder.DropColumn(
                name: "AllowEarlierOwnTurns",
                table: "telegram_identity_bindings");

            migrationBuilder.DropColumn(
                name: "history_start_generation",
                table: "telegram_identity_bindings");

            migrationBuilder.DropColumn(
                name: "AuthorPersonId",
                table: "telegram_conversation_history");

            migrationBuilder.DropColumn(
                name: "BotId",
                table: "telegram_conversation_history");

            migrationBuilder.DropColumn(
                name: "ChatId",
                table: "telegram_conversation_history");

            migrationBuilder.DropColumn(
                name: "DisclosedChildren",
                table: "telegram_conversation_history");

            migrationBuilder.DropColumn(
                name: "FamilyId",
                table: "telegram_conversation_history");

            migrationBuilder.AddForeignKey(
                name: "FK_telegram_conversation_history_telegram_pairings_PairingId",
                table: "telegram_conversation_history",
                column: "PairingId",
                principalTable: "telegram_pairings",
                principalColumn: "id",
                onDelete: ReferentialAction.Cascade);
        }
    }
}
