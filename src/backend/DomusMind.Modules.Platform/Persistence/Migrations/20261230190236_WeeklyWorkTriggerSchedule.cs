using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Platform.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class WeeklyWorkTriggerSchedule : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<TimeOnly?[]>(
                name: "weekly_at_local",
                schema: "platform",
                table: "work_triggers",
                type: "time without time zone[]",
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_work_triggers_weekly_at_local",
                schema: "platform",
                table: "work_triggers",
                sql: "weekly_at_local IS NULL OR (array_ndims(weekly_at_local) = 1 AND array_lower(weekly_at_local, 1) = 1 AND cardinality(weekly_at_local) = 7 AND cardinality(array_remove(weekly_at_local, NULL)) > 0)");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_work_triggers_weekly_at_local",
                schema: "platform",
                table: "work_triggers");

            migrationBuilder.DropColumn(
                name: "weekly_at_local",
                schema: "platform",
                table: "work_triggers");
        }
    }
}
