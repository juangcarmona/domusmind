using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Family.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddFamilyIcon : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "icon_png",
                schema: "family",
                table: "families",
                type: "character varying(131072)",
                maxLength: 131072,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "icon_png",
                schema: "family",
                table: "families");
        }
    }
}
