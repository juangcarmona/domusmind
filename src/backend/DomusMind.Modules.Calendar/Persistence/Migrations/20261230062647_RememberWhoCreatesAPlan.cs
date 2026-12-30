using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Calendar.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RememberWhoCreatesAPlan : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "calendar",
                table: "calendar_events",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "calendar",
                table: "calendar_events");
        }
    }
}
