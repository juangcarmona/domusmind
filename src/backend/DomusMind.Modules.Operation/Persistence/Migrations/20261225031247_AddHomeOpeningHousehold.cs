using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeOpeningHousehold : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "OpenedAt",
                schema: "operation",
                table: "home_assistant_connections",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OpenedByMemberId",
                schema: "operation",
                table: "home_assistant_connections",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "OpenedFamilyId",
                schema: "operation",
                table: "home_assistant_connections",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_home_assistant_connections_OpenedFamilyId",
                schema: "operation",
                table: "home_assistant_connections",
                column: "OpenedFamilyId");

            // A home opened before households were recorded belongs to nobody: close it, so a manager opens it again after the disclosure.
            migrationBuilder.Sql("UPDATE operation.home_assistant_connections SET \"OpenedToFamily\" = false WHERE \"OpenedToFamily\" AND \"OpenedFamilyId\" IS NULL;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropIndex(
                name: "IX_home_assistant_connections_OpenedFamilyId",
                schema: "operation",
                table: "home_assistant_connections");

            migrationBuilder.DropColumn(
                name: "OpenedAt",
                schema: "operation",
                table: "home_assistant_connections");

            migrationBuilder.DropColumn(
                name: "OpenedByMemberId",
                schema: "operation",
                table: "home_assistant_connections");

            migrationBuilder.DropColumn(
                name: "OpenedFamilyId",
                schema: "operation",
                table: "home_assistant_connections");
        }
    }
}
