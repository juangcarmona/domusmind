using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations;

[DbContext(typeof(KnowledgeDbContext))]
[Migration("20261226111500_ConfigureEmbeddingDimensions")]
internal sealed class ConfigureEmbeddingDimensions : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE knowledge.passages ALTER COLUMN embedding TYPE vector;");

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("ALTER TABLE knowledge.passages ALTER COLUMN embedding TYPE vector(768);");
}
