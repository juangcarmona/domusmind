using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Inbox.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveInboxToInboxSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS inbox");
            migrationBuilder.Sql("ALTER TABLE public.inbox_items SET SCHEMA inbox");
            migrationBuilder.Sql("ALTER TABLE public.inbox_proposals SET SCHEMA inbox");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE inbox.inbox_proposals SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE inbox.inbox_items SET SCHEMA public");
        }
    }
}
