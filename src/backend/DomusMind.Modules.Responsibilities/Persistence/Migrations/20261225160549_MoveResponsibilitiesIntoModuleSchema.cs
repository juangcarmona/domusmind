using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Responsibilities.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveResponsibilitiesIntoModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("CREATE SCHEMA IF NOT EXISTS responsibilities");
            migrationBuilder.Sql("ALTER TABLE public.responsibility_domains SET SCHEMA responsibilities");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE responsibilities.responsibility_domains SET SCHEMA public");
        }
    }
}
