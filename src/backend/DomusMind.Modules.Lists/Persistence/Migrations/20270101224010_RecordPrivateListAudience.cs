using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Lists.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordPrivateListAudience : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "private_as_child",
                schema: "lists",
                table: "shared_lists",
                type: "boolean",
                nullable: false,
                defaultValue: false);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "private_as_child",
                schema: "lists",
                table: "shared_lists");
        }
    }
}
