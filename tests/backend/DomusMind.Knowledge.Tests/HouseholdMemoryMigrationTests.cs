using DomusMind.Modules.Knowledge.Infrastructure;
using DomusMind.Modules.Knowledge.Memory;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Knowledge.Tests;

[Collection(ServerCollection.Name)]
public sealed class HouseholdMemoryMigrationTests(TestServer server)
{
    [Fact]
    public async Task The_migration_preserves_legacy_rows_but_never_assigns_them_to_a_household()
    {
        var connection = await server.CreateDatabaseAsync("memory_migration");
        await using var db = new KnowledgeDbContext(KnowledgePersistence.Options(connection));
        await db.GetService<IMigrator>().MigrateAsync("20261230093815_RememberPrivateHomeReferences");

        var id = Guid.NewGuid();
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            INSERT INTO knowledge.memory_entries (id, type, owner, audience, state, version, created_at, expires_at, body)
            VALUES ({id}, 'result', {MemoryWorld.AliceActor}, 'household', 'proposal', 2, now(), now() + interval '1 day', 'Synthetic legacy memory')
            """);

        await db.Database.MigrateAsync();
        var legacy = await db.MemoryEntries.AsNoTracking().SingleAsync();
        legacy.Id.Value.Should().Be(id);
        legacy.Version.Should().Be(2);
        legacy.Body.Should().Be("Synthetic legacy memory");
        legacy.HouseholdId.Should().BeNull();
        legacy.LegacyUnscoped.Should().BeTrue();
        var reader = new MemoryReader(db, new SourceRecheck(db, []), TimeProvider.System, new OpenGate());
        var actor = MemoryWorld.Actor(MemoryWorld.AliceActor);
        (await reader.ListAsync(actor, null, CancellationToken.None)).Should().BeEmpty();
        (await reader.ReadAsync(actor, id, CancellationToken.None)).Failure.Should().Be(Failure.NotFound);

        var downgrade = () => db.GetService<IMigrator>().MigrateAsync("20261230093815_RememberPrivateHomeReferences");
        await downgrade.Should().ThrowAsync<NotSupportedException>();
        (await db.MemoryEntries.AsNoTracking().SingleAsync()).LegacyUnscoped.Should().BeTrue();
    }
}
