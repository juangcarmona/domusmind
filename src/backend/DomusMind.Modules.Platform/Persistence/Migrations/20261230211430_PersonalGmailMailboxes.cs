using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class PersonalGmailMailboxes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "gmail_consents",
                schema: "platform",
                columns: table => new
                {
                    StateHash = table.Column<string>(type: "character varying(64)", maxLength: 64, nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    RedirectUri = table.Column<string>(type: "character varying(2048)", maxLength: 2048, nullable: false),
                    ProtectedVerifier = table.Column<string>(type: "text", nullable: false),
                    ExpiresAt = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gmail_consents", x => x.StateHash);
                });

            migrationBuilder.CreateTable(
                name: "gmail_mailboxes",
                schema: "platform",
                columns: table => new
                {
                    Id = table.Column<Guid>(type: "uuid", nullable: false),
                    HouseholdId = table.Column<Guid>(type: "uuid", nullable: false),
                    MemberId = table.Column<Guid>(type: "uuid", nullable: false),
                    OwnerAccountId = table.Column<Guid>(type: "uuid", nullable: false),
                    GoogleSubject = table.Column<string>(type: "character varying(200)", maxLength: 200, nullable: false),
                    Address = table.Column<string>(type: "character varying(256)", maxLength: 256, nullable: false),
                    ProtectedRefreshToken = table.Column<string>(type: "text", nullable: false),
                    Revision = table.Column<Guid>(type: "uuid", nullable: false)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_gmail_mailboxes", x => x.Id);
                });

            migrationBuilder.CreateIndex(
                name: "IX_gmail_consents_ExpiresAt",
                schema: "platform",
                table: "gmail_consents",
                column: "ExpiresAt");

            migrationBuilder.CreateIndex(
                name: "IX_gmail_mailboxes_HouseholdId_MemberId_OwnerAccountId",
                schema: "platform",
                table: "gmail_mailboxes",
                columns: new[] { "HouseholdId", "MemberId", "OwnerAccountId" });

            migrationBuilder.CreateIndex(
                name: "ux_gmail_mailbox_google_subject",
                schema: "platform",
                table: "gmail_mailboxes",
                column: "GoogleSubject",
                unique: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropTable(
                name: "gmail_consents",
                schema: "platform");

            migrationBuilder.DropTable(
                name: "gmail_mailboxes",
                schema: "platform");
        }
    }
}
