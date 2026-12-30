using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class RememberPrivateHomeReferences : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "remembered_home_references",
                schema: "knowledge",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    AccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    Kind = table.Column<string>(type: "character varying(100)", maxLength: 100, nullable: false),
                    ConnectionId = table.Column<Guid>(type: "uuid", nullable: false),
                    EntityId = table.Column<string>(type: "character varying(255)", maxLength: 255, nullable: false),
                    ConfirmedAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_remembered_home_references", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_remembered_home_references_FamilyId_AccountId_Kind",
                schema: "knowledge",
                table: "remembered_home_references",
                columns: new[] { "FamilyId", "AccountId", "Kind" },
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM knowledge.remembered_home_references) THEN
                        RAISE EXCEPTION 'Cannot remove the schema while remembered home references exist';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "remembered_home_references",
                schema: "knowledge");
        }
    }
}
