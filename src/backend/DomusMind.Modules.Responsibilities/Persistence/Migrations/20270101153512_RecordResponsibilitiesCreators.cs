using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Responsibilities.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordResponsibilitiesCreators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "responsibilities",
                table: "responsibility_domains",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "responsibilities",
                table: "responsibility_domains");
        }
    }
}
