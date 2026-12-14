using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramGroupPairing : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telegram_pairings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    bot_username = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    chat_id = table.Column<long>(type: "bigint", nullable: false),
                    chat_title = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    state = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    reason = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    manager_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    generation = table.Column<long>(type: "bigint", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    evidence_epoch = table.Column<long>(type: "bigint", nullable: false),
                    attested_binding_ids = table.Column<string>(type: "text", nullable: false),
                    attested_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_pairings", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "telegram_security_audit",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    binding_id = table.Column<Guid>(type: "uuid", nullable: true),
                    actor_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    action = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_security_audit", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "telegram_binding_challenges",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    nonce_hash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    observed_telegram_user_id = table.Column<long>(type: "bigint", nullable: true),
                    observed_update_id = table.Column<long>(type: "bigint", nullable: true),
                    observed_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_closed = table.Column<bool>(type: "boolean", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_binding_challenges", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_binding_challenges_telegram_pairings_pairing_id",
                        column: x => x.pairing_id,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telegram_identity_bindings",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    person_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    telegram_user_id = table.Column<long>(type: "bigint", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    proved_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_identity_bindings", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_identity_bindings_telegram_pairings_pairing_id",
                        column: x => x.pairing_id,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_binding_challenges_expires_at_utc",
                table: "telegram_binding_challenges",
                column: "expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_binding_challenges_nonce_hash",
                table: "telegram_binding_challenges",
                column: "nonce_hash",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_binding_challenges_pairing_id_user_id",
                table: "telegram_binding_challenges",
                columns: new[] { "pairing_id", "user_id" },
                unique: true,
                filter: "\"is_closed\" = false");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_identity_bindings_bot_id_telegram_user_id",
                table: "telegram_identity_bindings",
                columns: new[] { "bot_id", "telegram_user_id" },
                unique: true,
                filter: "\"revoked_at_utc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_identity_bindings_bot_id_user_id",
                table: "telegram_identity_bindings",
                columns: new[] { "bot_id", "user_id" },
                unique: true,
                filter: "\"revoked_at_utc\" IS NULL");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_identity_bindings_pairing_id",
                table: "telegram_identity_bindings",
                column: "pairing_id");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_pairings_chat_id",
                table: "telegram_pairings",
                column: "chat_id",
                unique: true,
                filter: "\"state\" <> 'Revoked'");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_pairings_family_id",
                table: "telegram_pairings",
                column: "family_id",
                unique: true,
                filter: "\"state\" <> 'Revoked'");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_security_audit_binding_id",
                table: "telegram_security_audit",
                column: "binding_id");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_security_audit_pairing_id_actor_user_id_action_at_~",
                table: "telegram_security_audit",
                columns: new[] { "pairing_id", "actor_user_id", "action", "at_utc" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_binding_challenges");

            migrationBuilder.DropTable(
                name: "telegram_identity_bindings");

            migrationBuilder.DropTable(
                name: "telegram_security_audit");

            migrationBuilder.DropTable(
                name: "telegram_pairings");
        }
    }
}
