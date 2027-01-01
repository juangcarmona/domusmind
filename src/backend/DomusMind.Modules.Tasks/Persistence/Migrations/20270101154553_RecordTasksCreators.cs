using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class RecordTasksCreators : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "tasks",
                table: "routines",
                type: "uuid",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "created_by_member_id",
                schema: "tasks",
                table: "household_tasks",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "tasks",
                table: "routines");

            migrationBuilder.DropColumn(
                name: "created_by_member_id",
                schema: "tasks",
                table: "household_tasks");
        }
    }
}
