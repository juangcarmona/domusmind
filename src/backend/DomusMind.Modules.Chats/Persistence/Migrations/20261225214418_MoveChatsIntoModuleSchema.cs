using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Chats.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveChatsIntoModuleSchema : Migration
    {
        private static readonly string[] Tables =
        [
            "chat_threads", "chat_thread_participants", "chat_messages", "assistant_provider_routes"
        ];

        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS chats");
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE public.{table} SET SCHEMA chats");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            foreach (var table in Tables)
                migrationBuilder.Sql($"ALTER TABLE chats.{table} SET SCHEMA public");
        }
    }
}
