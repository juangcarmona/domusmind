using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRepositoryApplications : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "application_policy_hash",
                schema: "operation",
                table: "nodes",
                type: "character varying(64)",
                maxLength: 64,
                nullable: true);

            migrationBuilder.AddColumn<bool>(
                name: "application_ready",
                schema: "operation",
                table: "nodes",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "application_seen_at",
                schema: "operation",
                table: "nodes",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "application_target",
                schema: "operation",
                table: "nodes",
                type: "character varying(4096)",
                maxLength: 4096,
                nullable: true);

            migrationBuilder.CreateTable(
                name: "repository_applications",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    root_work_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    profile_revision = table.Column<Guid>(type: "uuid", nullable: false),
                    preparation_id = table.Column<Guid>(type: "uuid", nullable: false),
                    artifact_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    specification_digest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    preview = table.Column<string>(type: "character varying(65536)", maxLength: 65536, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    work_not_after = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    receipt_execution_id = table.Column<Guid>(type: "uuid", nullable: true),
                    receipt_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: true),
                    receipt = table.Column<string>(type: "character varying(16384)", maxLength: 16384, nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repository_applications", x => x.id);
                    table.ForeignKey(
                        name: "FK_repository_applications_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                    table.ForeignKey(
                        name: "FK_repository_applications_repository_preparations_preparation~",
                        column: x => x.preparation_id,
                        principalSchema: "operation",
                        principalTable: "repository_preparations",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_repository_applications_node_id",
                schema: "operation",
                table: "repository_applications",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "IX_repository_applications_owner_account_id_created_at",
                schema: "operation",
                table: "repository_applications",
                columns: new[] { "owner_account_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_repository_applications_preparation_id",
                schema: "operation",
                table: "repository_applications",
                column: "preparation_id");

            migrationBuilder.CreateIndex(
                name: "IX_repository_applications_root_work_id",
                schema: "operation",
                table: "repository_applications",
                column: "root_work_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "repository_applications",
                schema: "operation");

            migrationBuilder.DropColumn(
                name: "application_policy_hash",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "application_ready",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "application_seen_at",
                schema: "operation",
                table: "nodes");

            migrationBuilder.DropColumn(
                name: "application_target",
                schema: "operation",
                table: "nodes");
        }
    }
}
