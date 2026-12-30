using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RetainPreparationArtifacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "artifact",
                schema: "operation",
                table: "repository_preparations",
                type: "character varying(8388608)",
                maxLength: 8388608,
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "artifact_captured_at",
                schema: "operation",
                table: "repository_preparations",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "artifact_execution_id",
                schema: "operation",
                table: "repository_preparations",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "artifact_sha256",
                schema: "operation",
                table: "repository_preparations",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "artifact",
                schema: "operation",
                table: "repository_preparations");

            migrationBuilder.DropColumn(
                name: "artifact_captured_at",
                schema: "operation",
                table: "repository_preparations");

            migrationBuilder.DropColumn(
                name: "artifact_execution_id",
                schema: "operation",
                table: "repository_preparations");

            migrationBuilder.DropColumn(
                name: "artifact_sha256",
                schema: "operation",
                table: "repository_preparations");
        }
    }
}
