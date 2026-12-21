using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordTelegramSpecialistProvenance : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "specialist_execution_id",
                table: "telegram_executions",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialist_model",
                table: "telegram_executions",
                type: "character varying(200)",
                maxLength: 200,
                nullable: true);

            migrationBuilder.AddColumn<string>(
                name: "specialist_source",
                table: "telegram_executions",
                type: "character varying(40)",
                maxLength: 40,
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "specialist_execution_id",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "specialist_model",
                table: "telegram_executions");

            migrationBuilder.DropColumn(
                name: "specialist_source",
                table: "telegram_executions");
        }
    }
}
