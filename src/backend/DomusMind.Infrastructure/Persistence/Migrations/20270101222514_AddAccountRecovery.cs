using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddAccountRecovery : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<bool>(
                name: "OperatorRecovery",
                table: "external_access_invitations",
                type: "boolean",
                nullable: false,
                defaultValue: false);

            migrationBuilder.AddColumn<Guid>(
                name: "RecoveryFamilyId",
                table: "external_access_invitations",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateTable(
                name: "recovery_notices",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    RecipientId = table.Column<Guid>(type: "uuid", nullable: false),
                    FamilyId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    SentAtUtc = table.Column<DateTime>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_recovery_notices", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_recovery_notices_RecipientId",
                table: "recovery_notices",
                column: "RecipientId");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "recovery_notices");

            migrationBuilder.DropColumn(
                name: "OperatorRecovery",
                table: "external_access_invitations");

            migrationBuilder.DropColumn(
                name: "RecoveryFamilyId",
                table: "external_access_invitations");
        }
    }
}
