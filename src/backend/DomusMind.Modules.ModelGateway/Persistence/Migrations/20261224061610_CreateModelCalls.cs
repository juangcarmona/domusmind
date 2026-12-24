using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.ModelGateway.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class CreateModelCalls : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(
                name: "models");

            migrationBuilder.CreateTable(
                name: "model_calls",
                schema: "models",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    item_id = table.Column<Guid>(type: "uuid", nullable: false),
                    endpoint_name = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    endpoint_kind = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: true),
                    model = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    status = table.Column<string>(type: "character varying(32)", maxLength: 32, nullable: false),
                    upstream_status = table.Column<int>(type: "integer", nullable: true),
                    duration_ms = table.Column<int>(type: "integer", nullable: false),
                    prompt_tokens = table.Column<int>(type: "integer", nullable: true),
                    completion_tokens = table.Column<int>(type: "integer", nullable: true),
                    created_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_model_calls", x => x.id);
                    table.CheckConstraint("ck_model_calls_status", "status IN ('ok','model_unavailable','no_allowed_endpoint')");
                });

            migrationBuilder.CreateIndex(
                name: "ix_model_calls_created_at",
                schema: "models",
                table: "model_calls",
                column: "created_at");

            migrationBuilder.CreateIndex(
                name: "ix_model_calls_item_id",
                schema: "models",
                table: "model_calls",
                column: "item_id");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "model_calls",
                schema: "models");
        }
    }
}
