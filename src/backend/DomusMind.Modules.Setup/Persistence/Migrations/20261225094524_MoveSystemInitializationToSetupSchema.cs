using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Setup.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveSystemInitializationToSetupSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "setup");
            migrationBuilder.Sql("ALTER TABLE IF EXISTS public.system_initialization SET SCHEMA setup;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE IF EXISTS setup.system_initialization SET SCHEMA public;");
        }
    }
}
