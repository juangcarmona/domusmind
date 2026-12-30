using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RemoveInbox : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            // The product has no Inbox (#439). A new database still has its tables in public; an existing one moved them to their own schema.
            migrationBuilder.Sql("DROP TABLE IF EXISTS public.inbox_proposals, public.inbox_items");
            migrationBuilder.Sql("DROP SCHEMA IF EXISTS inbox CASCADE");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            // Nothing to return: the earlier version keeps working without these tables, and only a backup has their records.
        }
    }
}
