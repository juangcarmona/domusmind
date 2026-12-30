using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DomusMind.Infrastructure.Tests.Chats;

public sealed class ChatsMigrationPostgreSqlTests
{
    [AssetPostgreSqlFact]
    public async Task Removing_the_shared_chats_keeps_only_the_notices()
    {
        await using var fixture = await StartAsync();
        await using var core = fixture.Value.CreateContext();
        await using var chats = fixture.Value.CreateChatsContext();
        var migrator = chats.GetService<IMigrator>();
        var removal = Assert.Single(chats.Database.GetMigrations(), name => name.EndsWith("_RemoveSharedChats"));
        await migrator.MigrateAsync(chats.Database.GetMigrations().TakeWhile(name => name != removal).Last());
        await core.Database.ExecuteSqlRawAsync("""
            INSERT INTO chats.chat_threads (id, family_id, title, kind, created_by_member_id, created_at_utc) VALUES
                ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-0000000000f1', 'Family', 'Household', '00000000-0000-0000-0000-0000000000a1', now()),
                ('00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-0000000000f1', 'Notices', 'Notices', '00000000-0000-0000-0000-0000000000a1', now());
            INSERT INTO chats.chat_thread_participants (chat_thread_id, member_id) VALUES
                ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-0000000000a1'),
                ('00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-0000000000a2'),
                ('00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-0000000000a1');
            INSERT INTO chats.chat_messages (id, chat_thread_id, family_id, author_member_id, author_type, text, fallback_occurred, created_at_utc, agent_name) VALUES
                ('00000000-0000-0000-0000-00000000000a', '00000000-0000-0000-0000-000000000001', '00000000-0000-0000-0000-0000000000f1', '00000000-0000-0000-0000-0000000000a1', 'Member', 'Earlier shared text', false, now(), NULL),
                ('00000000-0000-0000-0000-00000000000b', '00000000-0000-0000-0000-000000000002', '00000000-0000-0000-0000-0000000000f1', NULL, 'Assistant', 'Current notice', false, now(), 'Owl');
            """);

        await migrator.MigrateAsync();

        var thread = Assert.Single(await chats.Threads.AsNoTracking().Include(item => item.Participants).ToListAsync());
        Assert.Equal("Notices", thread.Kind);
        Assert.Single(thread.Participants);
        var notice = Assert.Single(await chats.Messages.AsNoTracking().ToListAsync());
        Assert.Equal(("Owl", "Current notice"), (notice.AgentName, notice.Text));
        Assert.Equal(1, await CountAsync(core, "SELECT count(*)::integer AS \"Value\" FROM chats.chat_thread_participants"));
        Assert.Equal(0, await CountAsync(core, "SELECT count(*)::integer AS \"Value\" FROM information_schema.tables WHERE table_name = 'assistant_provider_routes'"));
    }

    [AssetPostgreSqlFact]
    public async Task No_foreign_key_crosses_the_module_boundary()
    {
        await using var fixture = await StartAsync();
        await using var core = fixture.Value.CreateContext();
        Assert.Equal(0, await CountAsync(core, "SELECT count(*)::integer AS \"Value\" FROM pg_constraint c " +
            "WHERE c.contype = 'f' AND ((c.conrelid::regclass::text LIKE 'chats.%') <> (c.confrelid::regclass::text LIKE 'chats.%'))"));
    }

    private static Task<int> CountAsync(DomusMindDbContext core, string sql) => core.Database.SqlQueryRaw<int>(sql).SingleAsync();

    private static async Task<Started> StartAsync()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        return new(fixture);
    }

    private sealed record Started(AssetPostgreSqlFixture Value) : IAsyncDisposable
    {
        public async ValueTask DisposeAsync() => await Value.DisposeAsync();
    }
}
