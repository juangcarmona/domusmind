using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations;

[DbContext(typeof(KnowledgeDbContext))]
[Migration("20261227003000_AddIndexEmbeddingProfile")]
internal sealed class AddIndexEmbeddingProfile : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        CREATE TABLE knowledge.index_embedding_profile (
            id integer PRIMARY KEY,
            profile text NULL,
            CONSTRAINT ck_index_embedding_profile_single_row CHECK (id = 1));
        INSERT INTO knowledge.index_embedding_profile (id) VALUES (1);
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        migrationBuilder.Sql("DROP TABLE knowledge.index_embedding_profile;");
}
