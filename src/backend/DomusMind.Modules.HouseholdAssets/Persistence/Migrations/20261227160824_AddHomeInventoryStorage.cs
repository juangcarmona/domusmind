using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.HouseholdAssets.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class AddHomeInventoryStorage : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<string>(
                name: "placement",
                schema: "householdassets",
                table: "household_assets",
                type: "character varying(300)",
                maxLength: 300,
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "quantity",
                schema: "householdassets",
                table: "household_assets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<int>(
                name: "vintage",
                schema: "householdassets",
                table: "household_assets",
                type: "integer",
                nullable: true);

            migrationBuilder.AddColumn<Guid>(
                name: "home_id",
                schema: "householdassets",
                table: "household_asset_locations",
                type: "uuid",
                nullable: true);
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropColumn(
                name: "placement",
                schema: "householdassets",
                table: "household_assets");

            migrationBuilder.DropColumn(
                name: "quantity",
                schema: "householdassets",
                table: "household_assets");

            migrationBuilder.DropColumn(
                name: "vintage",
                schema: "householdassets",
                table: "household_assets");

            migrationBuilder.DropColumn(
                name: "home_id",
                schema: "householdassets",
                table: "household_asset_locations");
        }
    }
}
