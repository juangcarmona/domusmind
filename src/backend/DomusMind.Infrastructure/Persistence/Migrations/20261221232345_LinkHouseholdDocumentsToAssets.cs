using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class LinkHouseholdDocumentsToAssets : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.AddColumn<Guid>(
                name: "asset_id",
                table: "household_documents",
                type: "uuid",
                nullable: true);

            migrationBuilder.CreateIndex(
                name: "IX_household_documents_family_id_asset_id",
                table: "household_documents",
                columns: new[] { "family_id", "asset_id" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM household_documents WHERE asset_id IS NOT NULL) THEN
                        RAISE EXCEPTION 'Document-to-asset associations exist. Restore the pre-migration backup instead.';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropIndex(
                name: "IX_household_documents_family_id_asset_id",
                table: "household_documents");

            migrationBuilder.DropColumn(
                name: "asset_id",
                table: "household_documents");
        }
    }
}
