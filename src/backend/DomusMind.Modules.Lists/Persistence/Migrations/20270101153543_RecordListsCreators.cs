using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Lists.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordListsCreators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "lists",
                table: "shared_lists",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "lists",
                table: "shared_list_items",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "lists",
                table: "shared_lists");

            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "lists",
                table: "shared_list_items");
        }
    }
}
