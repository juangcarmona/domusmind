using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WorkTreeAndBudget : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_work_items_status",
                schema: "platform",
                table: "work_items");

            migrationBuilder.AddColumn<DateTimeOffset>(
                name: "cancelled_at",
                schema: "platform",
                table: "work_items",
                type: "timestamp with time zone",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "depth",
                schema: "platform",
                table: "work_items",
                type: "integer",
                nullable: false,
                defaultValue: 0);

            migrationBuilder.AddColumn<bool>(
                name: "document_derived",
                schema: "platform",
                table: "work_items",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "parent_id",
                schema: "platform",
                table: "work_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "requester",
                schema: "platform",
                table: "work_items",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "root_id",
                schema: "platform",
                table: "work_items",
                type: "uuid",
                nullable: false,
                defaultValue: new Guid("00000000-0000-0000-0000-000000000000"));

            migrationBuilder.AddColumn<string>(
                name: "routing",
                schema: "platform",
                table: "work_items",
                type: "character varying(16)",
                maxLength: 16,
                nullable: false,
                defaultValue: "local_only");

            migrationBuilder.CreateTable(
                name: "work_budgets",
                schema: "platform",
                columns: table => new
                {
                    root_id = table.Column<Guid>(type: "uuid", nullable: false),
                    model_calls_limit = table.Column<int>(type: "integer", nullable: false),
                    model_calls_used = table.Column<int>(type: "integer", nullable: false),
                    tokens_limit = table.Column<int>(type: "integer", nullable: false),
                    tokens_used = table.Column<int>(type: "integer", nullable: false),
                    children_limit = table.Column<int>(type: "integer", nullable: false),
                    children_used = table.Column<int>(type: "integer", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_budgets", x => x.root_id);
                    table.CheckConstraint("ck_work_budgets_within_limits", "model_calls_used BETWEEN 0 AND model_calls_limit AND tokens_used BETWEEN 0 AND tokens_limit AND children_used BETWEEN 0 AND children_limit");
                    table.ForeignKey(
                        name: "FK_work_budgets_work_items_root_id",
                        column: x => x.root_id,
                        principalSchema: "platform",
                        principalTable: "work_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateTable(
                name: "work_contributions",
                schema: "platform",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    root_id = table.Column<Guid>(type: "uuid", nullable: false),
                    child_id = table.Column<Guid>(type: "uuid", nullable: false),
                    ordinal = table.Column<int>(type: "integer", nullable: false),
                    agent = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    part = table.Column<string>(type: "character varying(48)", maxLength: 48, nullable: false),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_work_contributions", x => x.id);
                    table.ForeignKey(
                        name: "FK_work_contributions_work_items_child_id",
                        column: x => x.child_id,
                        principalSchema: "platform",
                        principalTable: "work_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                    table.ForeignKey(
                        name: "FK_work_contributions_work_items_root_id",
                        column: x => x.root_id,
                        principalSchema: "platform",
                        principalTable: "work_items",
                        principalColumn: "id",
                        onDelete: ReferentialAction.Cascade);
                });

            // Rows queued before the tree existed are their own root, act for the requester in their payload, and get the
            // default budget (6 model calls, 20000 tokens, 2 children).
            migrationBuilder.Sql("""
                UPDATE platform.work_items
                SET root_id = id, requester = NULLIF(payload ->> 'requestedBy', '')::uuid;
                INSERT INTO platform.work_budgets
                    (root_id, model_calls_limit, model_calls_used, tokens_limit, tokens_used, children_limit, children_used)
                SELECT id, 6, 0, 20000, 0, 2, 0 FROM platform.work_items;
                """);

            migrationBuilder.CreateIndex(
                name: "ix_work_items_parent_id",
                schema: "platform",
                table: "work_items",
                column: "parent_id");

            migrationBuilder.CreateIndex(
                name: "ix_work_items_root_id",
                schema: "platform",
                table: "work_items",
                column: "root_id");

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_items_depth",
                schema: "platform",
                table: "work_items",
                sql: "depth BETWEEN 0 AND 1");

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_items_routing",
                schema: "platform",
                table: "work_items",
                sql: "routing IN ('local_only','hosted_allowed')");

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_items_status",
                schema: "platform",
                table: "work_items",
                sql: "status IN ('queued','claimed','completed','failed','expired','cancelled')");

            migrationBuilder.CreateIndex(
                name: "ux_work_contributions_child_id",
                schema: "platform",
                table: "work_contributions",
                column: "child_id",
                unique: true);

            migrationBuilder.CreateIndex(
                name: "ux_work_contributions_root_id_ordinal",
                schema: "platform",
                table: "work_contributions",
                columns: new[] { "root_id", "ordinal" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "work_budgets",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "work_contributions",
                schema: "platform");

            migrationBuilder.DropIndex(
                name: "ix_work_items_parent_id",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropIndex(
                name: "ix_work_items_root_id",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_work_items_depth",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_work_items_routing",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropCheckConstraint(
                name: "ck_work_items_status",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "cancelled_at",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "depth",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "document_derived",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "parent_id",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "requester",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "root_id",
                schema: "platform",
                table: "work_items");

            migrationBuilder.DropColumn(
                name: "routing",
                schema: "platform",
                table: "work_items");

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_items_status",
                schema: "platform",
                table: "work_items",
                sql: "status IN ('queued','claimed','completed','failed','expired')");
        }
    }
}
