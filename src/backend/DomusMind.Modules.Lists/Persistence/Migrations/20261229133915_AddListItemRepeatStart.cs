using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Lists.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddListItemRepeatStart : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateOnly>(
                name: "repeat_set_on",
                schema: "lists",
                table: "shared_list_items",
                type: "date",
                nullable: true);

            // Nobody recorded when the existing repeats were set. The last change of the item is the closest known day.
            migrationBuilder.Sql(
                """UPDATE lists.shared_list_items SET repeat_set_on = (updated_at_utc AT TIME ZONE 'UTC')::date WHERE repeat IS NOT NULL;""");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "repeat_set_on",
                schema: "lists",
                table: "shared_list_items");
        }
    }
}
