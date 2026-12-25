using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AssignHomeConnections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "AssignedFamilyId",
                schema: "operation",
                table: "home_assistant_connections",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_home_assistant_connections_AssignedFamilyId",
                schema: "operation",
                table: "home_assistant_connections",
                column: "AssignedFamilyId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_home_assistant_connections_AssignedFamilyId",
                schema: "operation",
                table: "home_assistant_connections");

            migrationBuilder.DropColumn(
                name: "AssignedFamilyId",
                schema: "operation",
                table: "home_assistant_connections");
        }
    }
}
