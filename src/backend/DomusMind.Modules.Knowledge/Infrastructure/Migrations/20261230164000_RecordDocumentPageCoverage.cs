using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations;

[DbContext(typeof(KnowledgeDbContext))]
[Migration("20261230164000_RecordDocumentPageCoverage")]
internal sealed class RecordDocumentPageCoverage : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE knowledge.sources ADD COLUMN missing_pages integer[];
        UPDATE knowledge.reconciliation_state SET index_generation = gen_random_uuid();
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE knowledge.sources DROP COLUMN missing_pages;");
}
