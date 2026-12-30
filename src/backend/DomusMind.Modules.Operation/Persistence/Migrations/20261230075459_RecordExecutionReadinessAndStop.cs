using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordExecutionReadinessAndStop : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "execution_engine_sha256",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "execution_engine_version",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "execution_policy_hash",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "execution_profile",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "execution_ready",
                schema: "operation",
                table: "nodes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "execution_seen_at",
                schema: "operation",
                table: "nodes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "stop_confirmed_at",
                schema: "operation",
                table: "node_executions",
                type: "timestamp with time zone",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "execution_engine_sha256",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "execution_engine_version",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "execution_policy_hash",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "execution_profile",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "execution_ready",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "execution_seen_at",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "stop_confirmed_at",
                schema: "operation",
                table: "node_executions");
        }
    }
}
