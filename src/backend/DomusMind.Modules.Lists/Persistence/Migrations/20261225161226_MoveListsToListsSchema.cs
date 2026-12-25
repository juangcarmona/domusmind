using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Lists.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveListsToListsSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS lists");
            migrationBuilder.Sql("ALTER TABLE public.shared_lists SET SCHEMA lists");
            migrationBuilder.Sql("ALTER TABLE public.shared_list_items SET SCHEMA lists");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE lists.shared_list_items SET SCHEMA public");
            migrationBuilder.Sql("ALTER TABLE lists.shared_lists SET SCHEMA public");
        }
    }
}
