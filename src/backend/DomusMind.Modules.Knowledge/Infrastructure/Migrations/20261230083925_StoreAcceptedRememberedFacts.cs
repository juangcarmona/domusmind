using System;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations
{
    /// <inheritdoc />
    public partial class StoreAcceptedRememberedFacts : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.CreateTable(
                name: "remembered_facts",
                schema: "knowledge",
                columns: table => new
                {
                    id = table.Column<Guid>(type: "uuid", nullable: false),
                    family_id = table.Column<Guid>(type: "uuid", nullable: false),
                    speaker_account_id = table.Column<Guid>(type: "uuid", nullable: false),
                    subject_member_id = table.Column<Guid>(type: "uuid", nullable: true),
                    audience = table.Column<string>(type: "character varying(16)", maxLength: 16, nullable: false),
                    topic = table.Column<string>(type: "character varying(160)", maxLength: 160, nullable: false),
                    statement = table.Column<string>(type: "character varying(500)", maxLength: 500, nullable: false),
                    confirmed_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: false),
                    expires_at = table.Column<DateTimeOffset>(type: "timestamp with time zone", nullable: true),
                    requires_consent = table.Column<bool>(type: "boolean", nullable: false),
                    approved_by_account_id = table.Column<Guid>(type: "uuid", nullable: true)
                },
                constraints: table =>
                {
                    table.PrimaryKey("PK_remembered_facts", x => x.id);
                    table.CheckConstraint("ck_remembered_fact_audience", "audience IN ('family', 'personal')");
                    table.CheckConstraint("ck_remembered_fact_consent", "NOT requires_consent OR (subject_member_id IS NOT NULL AND approved_by_account_id IS NOT NULL)");
                });

            migrationBuilder.CreateIndex(
                name: "IX_remembered_facts_family_id_audience_topic",
                schema: "knowledge",
                table: "remembered_facts",
                columns: new[] { "family_id", "audience", "topic" });
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
            migrationBuilder.Sql("""
                DO $$
                BEGIN
                    IF EXISTS (SELECT 1 FROM knowledge.remembered_facts) THEN
                        RAISE EXCEPTION 'Cannot remove the schema while remembered facts exist';
                    END IF;
                END $$;
                """);

            migrationBuilder.DropTable(
                name: "remembered_facts",
                schema: "knowledge");
        }
    }
}
