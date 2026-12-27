using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonalAgentPortrait : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "Portrait",
                schema: "platform",
                table: "personal_agent_drafts",
                type: "character varying(12)",
                maxLength: 12,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "Portrait",
                schema: "platform",
                table: "personal_agent_drafts");
        }
    }
}
