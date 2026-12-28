using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Removals.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class AddMemberScopedRecords : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_records_reason_kind",
                schema: "removals",
                table: "records");

            migrationBuilder.AddColumn<string>(
                name: "member_id",
                schema: "removals",
                table: "records",
                type: "character varying(128)",
                maxLength: 128,
                nullable: true);

            migrationBuilder.AddCheckConstraint(
                name: "ck_records_member_scope",
                schema: "removals",
                table: "records",
                sql: "(member_id IS NULL AND reason_kind <> 'lifted') OR (member_id IS NOT NULL AND reason_kind IN ('restricted','revoked','lifted') AND NOT retired)");

            migrationBuilder.AddCheckConstraint(
                name: "ck_records_reason_kind",
                schema: "removals",
                table: "records",
                sql: "reason_kind IN ('deleted','restricted','withdrawn','expired','revoked','lifted')");
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.DropCheckConstraint(
                name: "ck_records_member_scope",
                schema: "removals",
                table: "records");

            migrationBuilder.DropCheckConstraint(
                name: "ck_records_reason_kind",
                schema: "removals",
                table: "records");

            migrationBuilder.DropColumn(
                name: "member_id",
                schema: "removals",
                table: "records");

            migrationBuilder.AddCheckConstraint(
                name: "ck_records_reason_kind",
                schema: "removals",
                table: "records",
                sql: "reason_kind IN ('deleted','restricted','withdrawn','expired','revoked')");
        }
    }
}
