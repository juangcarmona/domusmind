using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations;

[DbContext(typeof(KnowledgeDbContext))]
[Migration("20261226210000_AddIndexGeneration")]
internal sealed class AddIndexGeneration : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE knowledge.reconciliation_state
            ADD COLUMN index_generation uuid NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
        ALTER TABLE knowledge.reconciliation_state ALTER COLUMN index_generation DROP DEFAULT;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE knowledge.reconciliation_state DROP COLUMN index_generation;");
}
