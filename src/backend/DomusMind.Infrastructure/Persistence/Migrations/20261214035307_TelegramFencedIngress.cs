using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramFencedIngress : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "telegram_executions",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    update_id = table.Column<long>(type: "bigint", nullable: false),
                    chat_id = table.Column<long>(type: "bigint", nullable: false),
                    reply_to_message_id = table.Column<long>(type: "bigint", nullable: false),
                    binding_id = table.Column<Guid>(type: "uuid", nullable: false),
                    grant_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_generation = table.Column<long>(type: "bigint", nullable: false),
                    binding_revision = table.Column<long>(type: "bigint", nullable: false),
                    grant_revision = table.Column<long>(type: "bigint", nullable: false),
                    stream_epoch = table.Column<long>(type: "bigint", nullable: false),
                    state = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    reason = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    received_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    body_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    input_ciphertext = table.Column<byte[]>(type: "bytea", nullable: true),
                    result_ciphertext = table.Column<byte[]>(type: "bytea", nullable: true),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: true),
                    claim_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_executions", x => x.id);
                });

            migrationBuilder.CreateTable(
                name: "telegram_read_grants",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    authorizer_user_id = table.Column<Guid>(type: "uuid", nullable: false),
                    pairing_generation = table.Column<long>(type: "bigint", nullable: false),
                    revision = table.Column<long>(type: "bigint", nullable: false),
                    capabilities_json = table.Column<string>(type: "text", nullable: false),
                    resource_ids_json = table.Column<string>(type: "text", nullable: false),
                    read_time_zone = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    disclosed_route_revision = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: false),
                    created_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    revoked_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_read_grants", x => x.id);
                    table.ForeignKey(
                        name: "FK_telegram_read_grants_telegram_pairings_pairing_id",
                        column: x => x.pairing_id,
                        principalTable: "telegram_pairings",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateTable(
                name: "telegram_streams",
                columns: table => new
                {
                    bot_id = table.Column<long>(type: "bigint", nullable: false),
                    owner_id = table.Column<Guid>(type: "uuid", nullable: false),
                    epoch = table.Column<long>(type: "bigint", nullable: false),
                    next_offset = table.Column<long>(type: "bigint", nullable: false),
                    time_floor_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    lease_expires_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false),
                    last_poll_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    is_continuous = table.Column<bool>(type: "boolean", nullable: false),
                    fault = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_streams", x => x.bot_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_body_expires_at_utc",
                table: "telegram_executions",
                column: "body_expires_at_utc");

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_bot_id_update_id",
                table: "telegram_executions",
                columns: new[] { "bot_id", "update_id" },
                unique: true);

            migrationBuilder.CreateIndex(
                name: "IX_telegram_executions_state_received_at_utc",
                table: "telegram_executions",
                columns: new[] { "state", "received_at_utc" });

            migrationBuilder.CreateIndex(
                name: "IX_telegram_read_grants_pairing_id",
                table: "telegram_read_grants",
                column: "pairing_id",
                unique: true,
                filter: "\"revoked_at_utc\" IS NULL");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_executions");

            migrationBuilder.DropTable(
                name: "telegram_read_grants");

            migrationBuilder.DropTable(
                name: "telegram_streams");
        }
    }
}
