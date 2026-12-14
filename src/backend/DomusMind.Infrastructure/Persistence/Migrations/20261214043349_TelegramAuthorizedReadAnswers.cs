using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class TelegramAuthorizedReadAnswers : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "grant_id",
                table: "telegram_security_audit",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "allow_inference",
                table: "telegram_read_grants",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "process_owner_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<DateTime>(
                name: "source_sent_at_utc",
                table: "telegram_executions",
                type: "timestamp with time zone",
                nullable: false,
                defaultValue: new DateTime(1, 1, 1, 0, 0, 0, 0, DateTimeKind.Unspecified));

            migrationBuilder.AddColumn<string>(
                name: "visibility",
                table: "shared_lists",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "Shared");

            migrationBuilder.CreateTable(
                name: "telegram_delivery_parts",
                columns: table => new
                {
                    execution_id = table.Column<Guid>(type: "uuid", nullable: false),
                    index = table.Column<int>(type: "integer", nullable: false),
                    state = table.Column<string>(type: "character varying(24)", maxLength: 24, nullable: false),
                    claim_id = table.Column<Guid>(type: "uuid", nullable: true),
                    attempted_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    message_id = table.Column<long>(type: "bigint", nullable: true),
                    reason = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    attempt_count = table.Column<int>(type: "integer", nullable: false),
                    next_attempt_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: true),
                    revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_telegram_delivery_parts", x => new { x.execution_id, x.index });
                    table.ForeignKey(
                        name: "FK_telegram_delivery_parts_telegram_executions_execution_id",
                        column: x => x.execution_id,
                        principalTable: "telegram_executions",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "telegram_delivery_parts");

            migrationBuilder.DropColumn(
                name: "grant_id",
                table: "telegram_security_audit");

            migrationBuilder.DropColumn(
                name: "allow_inference",
                table: "telegram_read_grants");

            migrationBuilder.DropColumn(
                name: "process_owner_id",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "source_sent_at_utc",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "visibility",
                table: "shared_lists");
        }
    }
}
