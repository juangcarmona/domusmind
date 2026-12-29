using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Modules.Knowledge.Infrastructure.Migrations;

[DbContext(typeof(KnowledgeDbContext))]
[Migration("20261229232000_ScopeAgentMemoryToHouseholds")]
internal sealed class ScopeAgentMemoryToHouseholds : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder) => migrationBuilder.Sql("""
        ALTER TABLE knowledge.memory_entries
            ADD COLUMN household_id uuid,
            ADD COLUMN legacy_unscoped boolean NOT NULL DEFAULT true;
        ALTER TABLE knowledge.memory_entries
            ALTER COLUMN legacy_unscoped SET DEFAULT false,
            ADD CONSTRAINT ck_memory_entries_household CHECK (legacy_unscoped = (household_id IS NULL));
        CREATE INDEX ix_memory_entries_household ON knowledge.memory_entries (household_id)
            WHERE household_id IS NOT NULL;
        ALTER TABLE knowledge.handoffs ADD COLUMN household_id uuid;
        """);

    protected override void Down(MigrationBuilder migrationBuilder) =>
        throw new NotSupportedException("Downgrading would expose unscoped agent memory.");
}
