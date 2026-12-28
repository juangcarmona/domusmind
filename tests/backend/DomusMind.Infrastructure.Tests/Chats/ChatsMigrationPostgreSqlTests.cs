using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Modules.Chats.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DomusMind.Infrastructure.Tests.Chats;

public sealed class ChatsMigrationPostgreSqlTests
{
    private static readonly string[] Tables = ["chat_threads", "chat_thread_participants", "chat_messages", "assistant_provider_routes"];

    [AssetPostgreSqlFact]
    public async Task Up_and_Down_move_the_tables_between_schemas_and_keep_every_row()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            await using var chats = fixture.CreateChatsContext();
            var thread = ChatThread.Create(ChatThreadId.New(), fixture.FamilyId, "Synthetic planning", "Household",
                fixture.MemberId.Value, [fixture.MemberId.Value, fixture.ForeignMemberId.Value], DateTime.UtcNow);
            var question = ChatMessage.PostMember(ChatMessageId.New(), thread.Id.Value, fixture.FamilyId,
                fixture.MemberId.Value, "@dm what is planned?", DateTime.UtcNow);
            var answer = ChatMessage.PostAssistant(ChatMessageId.New(), thread.Id.Value, fixture.FamilyId,
                "Nothing yet.", question.Id.Value, DateTime.UtcNow, "Synthetic provider", "Local");
            chats.Threads.Add(thread);
            chats.Messages.AddRange(question, answer);
            chats.AssistantProviderRoutes.Add(new AssistantProviderRouteRecord
                { FamilyId = fixture.FamilyId.Value, TargetsJson = "[]", UpdatedAtUtc = DateTime.UtcNow });
            await chats.SaveChangesAsync();
            var before = await Snapshot(core, "chats");
            Assert.Equal(new[] { 1, 2, 2, 1 }, before.Select(x => x.Count));

            var migrator = chats.GetService<IMigrator>();
            await migrator.MigrateAsync("0");
            Assert.Equal(before, await Snapshot(core, "public"));
            Assert.Equal(0, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM information_schema.tables WHERE table_schema = 'chats' AND table_name = ANY({0})", (object)Tables).SingleAsync());

            await migrator.MigrateAsync();
            Assert.Equal(before, await Snapshot(core, "chats"));
            var reloaded = await chats.Threads.AsNoTracking().Include(x => x.Participants).SingleAsync(x => x.Id == thread.Id);
            Assert.Equal(2, reloaded.Participants.Count);
            Assert.Equal(answer.Id.Value, (await chats.Messages.AsNoTracking().SingleAsync(x => x.ReplyToMessageId == question.Id.Value)).Id.Value);
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [AssetPostgreSqlFact]
    public async Task No_foreign_key_crosses_the_module_boundary()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            Assert.Equal(0, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM pg_constraint c " +
                "WHERE c.contype = 'f' AND ((c.conrelid::regclass::text LIKE 'chats.%') <> (c.confrelid::regclass::text LIKE 'chats.%'))").SingleAsync());
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [AssetPostgreSqlFact]
    public async Task The_core_migration_does_not_drop_the_moved_tables()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            await using var chats = fixture.CreateChatsContext();
            chats.AssistantProviderRoutes.Add(new AssistantProviderRouteRecord
                { FamilyId = fixture.FamilyId.Value, TargetsJson = "[]", UpdatedAtUtc = DateTime.UtcNow });
            await chats.SaveChangesAsync();
            var migrator = core.GetService<IMigrator>();
            var move = Assert.Single(core.Database.GetMigrations(), name => name.EndsWith("_MoveChatsToModule"));
            var previous = core.Database.GetMigrations().TakeWhile(name => name != move).Last();
            await chats.GetService<IMigrator>().MigrateAsync("0");
            Assert.Equal(1, await Count(core, "public.assistant_provider_routes"));
            await migrator.MigrateAsync(previous);
            Assert.Equal(1, await Count(core, "public.assistant_provider_routes"));
            await migrator.MigrateAsync(move);
            Assert.Equal(1, await Count(core, "public.assistant_provider_routes"));
            await chats.GetService<IMigrator>().MigrateAsync();
            Assert.Equal(1, await Count(core, "chats.assistant_provider_routes"));
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    private static Task<int> Count(DomusMind.Infrastructure.Persistence.DomusMindDbContext core, string table) => table switch
    {
        "public.assistant_provider_routes" => core.Database.SqlQueryRaw<int>(
            "SELECT count(*)::integer AS \"Value\" FROM public.assistant_provider_routes").SingleAsync(),
        "chats.assistant_provider_routes" => core.Database.SqlQueryRaw<int>(
            "SELECT count(*)::integer AS \"Value\" FROM chats.assistant_provider_routes").SingleAsync(),
        _ => throw new ArgumentOutOfRangeException(nameof(table)),
    };

    private const string Threads = "concat_ws('|', id, family_id, title, kind, created_by_member_id, created_at_utc) AS \"Value\"";
    private const string Participants = "concat_ws('|', chat_thread_id, member_id) AS \"Value\"";
    private const string Messages = "concat_ws('|', id, chat_thread_id, family_id, author_member_id, author_type, text, reply_to_message_id, provider_name, provider_hosting, fallback_occurred, created_at_utc) AS \"Value\"";
    private const string Routes = "concat_ws('|', family_id, targets_json, updated_at_utc) AS \"Value\"";

    private static async Task<List<List<string>>> Snapshot(DomusMind.Infrastructure.Persistence.DomusMindDbContext core, string schema)
    {
        var db = core.Database;
        return schema == "public"
            ?
            [
                await db.SqlQueryRaw<string>("SELECT " + Threads + " FROM public.chat_threads ORDER BY id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Participants + " FROM public.chat_thread_participants ORDER BY chat_thread_id, member_id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Messages + " FROM public.chat_messages ORDER BY id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Routes + " FROM public.assistant_provider_routes ORDER BY family_id").ToListAsync(),
            ]
            :
            [
                await db.SqlQueryRaw<string>("SELECT " + Threads + " FROM chats.chat_threads ORDER BY id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Participants + " FROM chats.chat_thread_participants ORDER BY chat_thread_id, member_id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Messages + " FROM chats.chat_messages ORDER BY id").ToListAsync(),
                await db.SqlQueryRaw<string>("SELECT " + Routes + " FROM chats.assistant_provider_routes ORDER BY family_id").ToListAsync(),
            ];
    }
}
