using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Platform.Persistence.Migrations;

[DbContext(typeof(PlatformDbContext))]
[Migration("20261230053400_BindAgentAnswersToDocumentVersions")]
internal sealed class BindAgentAnswersToDocumentVersions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE platform.work_items ADD COLUMN document_evidence jsonb NOT NULL DEFAULT '[]'::jsonb;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("""
            LOCK TABLE platform.work_items IN ACCESS EXCLUSIVE MODE;
            DO $$
            BEGIN
                IF EXISTS (SELECT 1 FROM platform.work_items WHERE document_derived) THEN
                    RAISE EXCEPTION 'Cannot remove document authorization while document answers exist';
                END IF;
            END $$;
            ALTER TABLE platform.work_items DROP COLUMN document_evidence;
            """);
}
