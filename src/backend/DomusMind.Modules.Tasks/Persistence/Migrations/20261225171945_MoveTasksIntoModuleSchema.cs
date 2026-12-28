using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Tasks.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveTasksIntoModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "tasks");
            migrationBuilder.Sql("ALTER TABLE public.household_tasks SET SCHEMA tasks;");
            migrationBuilder.Sql("ALTER TABLE public.routines SET SCHEMA tasks;");
            migrationBuilder.Sql("ALTER TABLE public.routine_target_members SET SCHEMA tasks;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE tasks.routine_target_members SET SCHEMA public;");
            migrationBuilder.Sql("ALTER TABLE tasks.routines SET SCHEMA public;");
            migrationBuilder.Sql("ALTER TABLE tasks.household_tasks SET SCHEMA public;");
        }
    }
}
