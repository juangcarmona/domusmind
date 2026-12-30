using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddRepositoryPreparations : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "repository_preparations",
                schema: "operation",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    root_work_id = table.Column<Guid>(type: "uuid", nullable: false),
                    owner_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    node_id = table.Column<Guid>(type: "uuid", nullable: false),
                    profile_revision = table.Column<Guid>(type: "uuid", nullable: false),
                    source_sha256 = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    specification_digest = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    preview = table.Column<string>(type: "character varying(32768)", maxLength: 32768, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    work_not_after = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    revision = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_repository_preparations", x => x.id);
                    table.ForeignKey(
                        name: "FK_repository_preparations_nodes_node_id",
                        column: x => x.node_id,
                        principalSchema: "operation",
                        principalTable: "nodes",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Restrict);
                });

            migrationBuilder.CreateIndex(
                name: "IX_repository_preparations_node_id",
                schema: "operation",
                table: "repository_preparations",
                column: "node_id");

            migrationBuilder.CreateIndex(
                name: "IX_repository_preparations_owner_account_id_created_at",
                schema: "operation",
                table: "repository_preparations",
                columns: new[] { "owner_account_id", "created_at" });

            migrationBuilder.CreateIndex(
                name: "IX_repository_preparations_root_work_id",
                schema: "operation",
                table: "repository_preparations",
                column: "root_work_id",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "repository_preparations",
                schema: "operation");
        }
    }
}
