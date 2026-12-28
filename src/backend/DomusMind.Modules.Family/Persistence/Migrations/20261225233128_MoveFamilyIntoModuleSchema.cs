using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Family.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveFamilyIntoModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "family");
            migrationBuilder.Sql("ALTER TABLE public.families SET SCHEMA family;");
            migrationBuilder.Sql("ALTER TABLE public.family_members SET SCHEMA family;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE family.family_members SET SCHEMA public;");
            migrationBuilder.Sql("ALTER TABLE family.families SET SCHEMA public;");
        }
    }
}
