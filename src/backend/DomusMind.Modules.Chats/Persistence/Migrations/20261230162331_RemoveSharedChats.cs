using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Chats.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveSharedChats : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // Conversations between members left the product (#439). Only the Notices thread of each member stays.
            migrationBuilder.Sql("DELETE FROM chats.chat_messages WHERE agent_name IS NULL OR chat_thread_id IN (SELECT id FROM chats.chat_threads WHERE kind <> 'Notices')");
            migrationBuilder.Sql("DELETE FROM chats.chat_thread_participants WHERE chat_thread_id IN (SELECT id FROM chats.chat_threads WHERE kind <> 'Notices')");
            migrationBuilder.Sql("DELETE FROM chats.chat_threads WHERE kind <> 'Notices'");

            migrationBuilder.DropTable(
                name: "assistant_provider_routes",
                schema: "chats");

            migrationBuilder.DropIndex(
                name: "IX_chat_messages_reply_to_message_id",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "author_member_id",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "author_type",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "fallback_occurred",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "provider_hosting",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "provider_name",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.DropColumn(
                name: "reply_to_message_id",
                schema: "chats",
                table: "chat_messages");

            migrationBuilder.AlterColumn<string>(
                name: "agent_name",
                schema: "chats",
                table: "chat_messages",
                type: "character varying(60)",
                maxLength: 60,
                nullable: false,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60,
                oldNullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AlterColumn<string>(
                name: "agent_name",
                schema: "chats",
                table: "chat_messages",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true,
                oldClrType: typeof(string),
                oldType: "character varying(60)",
                oldMaxLength: 60);

            migrationBuilder.AddColumn<Guid>(
                name: "author_member_id",
                schema: "chats",
                table: "chat_messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "author_type",
                schema: "chats",
                table: "chat_messages",
                type: "character varying(20)",
                maxLength: 20,
                nullable: false,
                defaultValue: "");

            migrationBuilder.AddColumn<bool>(
                name: "fallback_occurred",
                schema: "chats",
                table: "chat_messages",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<string>(
                name: "provider_hosting",
                schema: "chats",
                table: "chat_messages",
                type: "character varying(20)",
                maxLength: 20,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "provider_name",
                schema: "chats",
                table: "chat_messages",
                type: "character varying(60)",
                maxLength: 60,
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "reply_to_message_id",
                schema: "chats",
                table: "chat_messages",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "assistant_provider_routes",
                schema: "chats",
                columns: table => new
                {
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    targets_json = table.Column<string>(type: "text", nullable: false),
                    updated_at_utc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_assistant_provider_routes", x => x.family_id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_chat_messages_reply_to_message_id",
                schema: "chats",
                table: "chat_messages",
                column: "reply_to_message_id",
                unique: true);
        }
    }
}
