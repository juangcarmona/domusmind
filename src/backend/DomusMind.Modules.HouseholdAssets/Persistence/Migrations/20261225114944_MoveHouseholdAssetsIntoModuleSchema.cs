using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.HouseholdAssets.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class MoveHouseholdAssetsIntoModuleSchema : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.EnsureSchema(name: "householdassets");
            migrationBuilder.Sql("ALTER TABLE public.household_asset_locations SET SCHEMA householdassets;");
            migrationBuilder.Sql("ALTER TABLE public.household_assets SET SCHEMA householdassets;");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("ALTER TABLE householdassets.household_assets SET SCHEMA public;");
            migrationBuilder.Sql("ALTER TABLE householdassets.household_asset_locations SET SCHEMA public;");
        }
    }
}
