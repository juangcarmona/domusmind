using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddTelegramDocumentAnswerConsent : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "document_answer_authorizer_user_id",
                table: "telegram_pairings",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "document_answer_consent_generation",
                table: "telegram_pairings",
                type: "bigint",
                nullable: true);

            migrationBuilder.AddColumn<long>(
                name: "document_answer_consent_revision",
                table: "telegram_pairings",
                type: "bigint",
                nullable: false,
                defaultValue: 0L);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "document_answer_authorizer_user_id",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "document_answer_consent_generation",
                table: "telegram_pairings");

            migrationBuilder.DropColumn(
                name: "document_answer_consent_revision",
                table: "telegram_pairings");
        }
    }
}
