using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AllowRolledBackNotices : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_operator_notices_kind",
                schema: "platform",
                table: "operator_notices");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operator_notices_kind",
                schema: "platform",
                table: "operator_notices",
                sql: "kind IN ('skill_waiting','skill_auto_activated','skill_rolled_back')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_operator_notices_kind",
                schema: "platform",
                table: "operator_notices");

            migrationBuilder.AddCheckConstraint(
                name: "ck_operator_notices_kind",
                schema: "platform",
                table: "operator_notices",
                sql: "kind IN ('skill_waiting','skill_auto_activated')");
        }
    }
}
