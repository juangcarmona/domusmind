using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordRepositoryWorkspace : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "repository_policy_hash",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "repository_ready",
                schema: "operation",
                table: "nodes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "repository_seen_at",
                schema: "operation",
                table: "nodes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "repository_workspace",
                schema: "operation",
                table: "nodes",
                type: "character varying(16384)",
                maxLength: 16384,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "repository_policy_hash",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "repository_ready",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "repository_seen_at",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "repository_workspace",
                schema: "operation",
                table: "nodes");
        }
    }
}
