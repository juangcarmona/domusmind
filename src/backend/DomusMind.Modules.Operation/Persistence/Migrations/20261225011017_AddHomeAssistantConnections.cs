using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Operation.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeAssistantConnections : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "home_assistant_connections",
                schema: "operation",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HomeId = table.Column<Guid>(type: "uuid", nullable: false),
                    Name = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Configured = table.Column<bool>(type: "boolean", nullable: false),
                    Enabled = table.Column<bool>(type: "boolean", nullable: false),
                    Revision = table.Column<long>(type: "bigint", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_home_assistant_connections", x => x.Id);
                });

            migrationBuilder.CreateTable(
                name: "home_assistant_operations",
                schema: "operation",
                columns: table => new
                {
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    Key = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ObservedDefinitionHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    ReviewedDefinitionHash = table.Column<string>(type: "character varying(128)", maxLength: 128, nullable: true),
                    Authorized = table.Column<bool>(type: "boolean", nullable: false),
                    Verified = table.Column<bool>(type: "boolean", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_home_assistant_operations", x => new { x.ConnectionId, x.Key });
                    table.ForeignKey(
                        name: "FK_home_assistant_operations_home_assistant_connections_Connec~",
                        column: x => x.ConnectionId,
                        principalSchema: "operation",
                        principalTable: "home_assistant_connections",
                        principalColumn: "Id",
                        onDelete: ReferentialAction.Cascade);
                });

            migrationBuilder.CreateIndex(
                name: "IX_home_assistant_connections_HomeId",
                schema: "operation",
                table: "home_assistant_connections",
                column: "HomeId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "home_assistant_operations",
                schema: "operation");

            migrationBuilder.DropTable(
                name: "home_assistant_connections",
                schema: "operation");
        }
    }
}
