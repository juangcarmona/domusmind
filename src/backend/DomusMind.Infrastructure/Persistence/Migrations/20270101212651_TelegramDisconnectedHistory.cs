using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramDisconnectedHistory : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telegram_disconnected_conversations",
                columns: table => new
                {
                    PairingId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false),
                    DisconnectedAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    MemberIds = table.Column<Guid[]>(type: "uuid[]", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_disconnected_conversations", x => x.PairingId);
                });

            // Only recover a complete, attested roster. A partial set of authors cannot prove a child-only group.
            migrationBuilder.Sql("""
                INSERT INTO telegram_disconnected_conversations
                    ("PairingId", "FamilyId", "Revision", "DisconnectedAtUtc", "MemberIds")
                SELECT p.id, p.family_id, p.revision, p.revoked_at_utc, array_agg(b.person_id ORDER BY b.id)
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
                name: "IX_telegram_disconnected_conversations_FamilyId",
                table: "telegram_disconnected_conversations",
                column: "FamilyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_disconnected_conversations");
        }
    }
}
