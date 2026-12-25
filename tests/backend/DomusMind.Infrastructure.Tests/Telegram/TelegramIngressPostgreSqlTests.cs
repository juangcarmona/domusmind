using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramIngressPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task CompetingOwnersAreFencedAndExpiredEvidenceCannotBeUsed()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var a = Guid.NewGuid(); var b = Guid.NewGuid();
        var attempts = await Task.WhenAll(Acquire(f, a), Acquire(f, b));
        var winner = Assert.Single(attempts, x => x is not null)!;
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var streams = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
            Assert.False((await streams.ReadAsync(TelegramDatabaseFixture.BotId, default)).IsContinuous);
            Assert.Null(await streams.AcquireAsync(TelegramDatabaseFixture.BotId,
                winner.OwnerId == a ? b : a, default));
        }
        await Process(f, winner, []);
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.True((await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .ReadAsync(TelegramDatabaseFixture.BotId, default)).IsContinuous);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.False((await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .ReadAsync(TelegramDatabaseFixture.BotId, default)).IsContinuous);
        var replacement = (await Acquire(f, Guid.NewGuid()))!;
        Assert.True(replacement.Epoch > winner.Epoch);
        await Assert.ThrowsAsync<TelegramLeaseLostException>(() => Process(f, winner,
            [TelegramIngressPrivacyTests.Update("ordinary", updateId: 100, sent: f.Clock.Now.UtcDateTime)]));
        await using var db = f.Open();
        Assert.Equal(0, (await db.Set<TelegramStreamRecord>().SingleAsync()).NextOffset);
    }

    [TelegramPostgreSqlFact]
    public async Task OrdinaryConversationAdvancesOnlyTheCursorWithoutHouseholdReadsOrMessageRows()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var lease = (await Acquire(f, Guid.NewGuid()))!; f.Sql.Readers.Clear();
        Assert.Equal(101, await Process(f, lease,
            [TelegramIngressPrivacyTests.Update("private ordinary family discussion", sent: f.Clock.Now.UtcDateTime)]));
        Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("families", sql, StringComparison.OrdinalIgnoreCase));
        Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("telegram_pairings", sql, StringComparison.OrdinalIgnoreCase));
        Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("chat_messages", sql, StringComparison.OrdinalIgnoreCase));
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT count(*)::integer AS \"Value\" FROM chats.chat_messages").SingleAsync());
        Assert.Empty(await db.EventLog.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task IdentityObservationAndCheckpointCommitTogetherWithoutGrantOrInference()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await f.Pair();
        var lease = (await Acquire(f, Guid.NewGuid()))!;
        var challenge = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        var proof = TelegramIngressPrivacyTests.Update(challenge.Instruction, sent: f.Clock.Now.UtcDateTime);
        Assert.Equal(101, await Process(f, lease, [proof]));
        Assert.Equal(101, await Process(f, lease, [proof]));
        await using (var db = f.Open())
        {
            var observed = await db.Set<TelegramBindingChallengeRecord>().SingleAsync();
            Assert.Equal(100, observed.ObservedUpdateId);
            Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        }
        Assert.Equal("Bound", (await f.Send(new ConfirmTelegramIdentityCommand(f.FamilyId, f.ManagerId, challenge.ChallengeId))).State);
    }

    [TelegramPostgreSqlFact]
    public async Task AuthorizedMentionIsCommittedOnceWithProtectedOriginalAndReplyCorrelation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var lease = await PrepareAuthorized(f);
        f.Clock.Now = f.Clock.Now.AddSeconds(1).AddTicks(7); // PostgreSQL rounds timestamps to microseconds.
        var update = Mention(f, 100);
        Assert.Equal(101, await Process(f, lease, [update]));
        Assert.Equal(101, await Process(f, lease, [update]));
        await using var db = f.Open();
        var execution = Assert.Single(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal("Accepted", execution.State); Assert.Equal(20, execution.ReplyToMessageId);
        Assert.Equal(TelegramDatabaseFixture.ChatId, execution.ChatId);
        var bodies = f.Services.GetRequiredService<ITelegramTransientBodies>();
        Assert.Equal("😀 hoy @fixture_bot agenda", bodies.Read(execution.Id, "input", execution.InputCiphertext, execution.BodyExpiresAtUtc));
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT count(*)::integer AS \"Value\" FROM chats.chat_messages").SingleAsync()); Assert.Empty(await db.EventLog.ToListAsync());
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var restarted = (await Acquire(f, Guid.NewGuid()))!;
        await TelegramExecutionRetention.RecoverAsync(db, bodies, TelegramDatabaseFixture.BotId, restarted.Epoch, default);
        db.ChangeTracker.Clear(); execution = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Failed", execution.State); Assert.Null(execution.InputCiphertext);
        Assert.Null(bodies.Read(execution.Id, "input", execution.InputCiphertext, execution.BodyExpiresAtUtc));
        Assert.Equal(101, await Process(f, restarted, [update]));
        Assert.Single(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task LaterMembershipChangeInBatchIsDrainedBeforeEarlierMentionAdmission()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var lease = await PrepareAuthorized(f);
        var changed = JsonSerializer.SerializeToElement(new { update_id = 101,
            chat_member = new { chat = new { id = TelegramDatabaseFixture.ChatId } } });
        Assert.Equal(102, await Process(f, lease, [Mention(f, 100), changed]));
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal("Paused", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task NoGrantRevokedSenderExpiredGrantWrongDestinationAndStaleMessagesCannotBeAdmitted()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var lease = await PrepareAuthorized(f);
        await using var db = f.Open();
        await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(s => s.SetProperty(x => x.ExpiresAtUtc, f.Clock.Now.UtcDateTime), default);
        await Process(f, lease, [Mention(f, 100)]);
        await db.Set<TelegramReadGrantRecord>().ExecuteDeleteAsync();
        await Process(f, lease, [Mention(f, 101)]);
        await Process(f, lease, [TelegramIngressPrivacyTests.Update("@fixture_bot agenda", Entities(0), updateId: 102,
            sent: f.Clock.Now.UtcDateTime, chat: -123)]);
        await Process(f, lease, [TelegramIngressPrivacyTests.Update("@fixture_bot agenda", Entities(0), updateId: 103,
            sent: f.Clock.Now.UtcDateTime.AddMinutes(-31))]);
        await f.Send(new RevokeTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        await Process(f, lease, [Mention(f, 104)]);
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task MalformedEnvelopeNeverAdvancesCheckpointAndExpiredPayloadCleanupPreservesControlFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var lease = await PrepareAuthorized(f);
        await Assert.ThrowsAsync<TelegramTransportUnavailableException>(() => Process(f, lease,
            [JsonSerializer.SerializeToElement(new { message = new { text = "private" } })]));
        await Process(f, lease, [Mention(f, 100)]);
        await using var db = f.Open(); var execution = await db.Set<TelegramExecutionRecord>().SingleAsync();
        var bodies = f.Services.GetRequiredService<ITelegramTransientBodies>();
        f.Clock.Now = f.Clock.Now.AddHours(24);
        await TelegramExecutionRetention.PurgeAsync(db, bodies, f.Clock.Now.UtcDateTime, default);
        Assert.Null((await db.Set<TelegramExecutionRecord>().SingleAsync()).InputCiphertext);
        f.Clock.Now = f.Clock.Now.AddDays(30);
        await TelegramExecutionRetention.PurgeAsync(db, bodies, f.Clock.Now.UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(101, (await db.Set<TelegramStreamRecord>().SingleAsync()).NextOffset);
    }

    private static object[] Entities(int offset) => [new { type = "mention", offset, length = 12 }];
    private static JsonElement Mention(TelegramDatabaseFixture f, long id) => TelegramIngressPrivacyTests.Update(
        "😀 hoy @fixture_bot agenda", Entities(7), updateId: id, sent: f.Clock.Now.UtcDateTime);
    private static async Task<TelegramStreamRecord?> Acquire(TelegramDatabaseFixture f, Guid owner)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .AcquireAsync(TelegramDatabaseFixture.BotId, owner, default);
    }
    private static async Task<long> Process(TelegramDatabaseFixture f, TelegramStreamRecord lease, IReadOnlyList<JsonElement> batch)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(TelegramDatabaseFixture.BotId, "fixture_bot"), lease.OwnerId, lease.Epoch,
            TelegramMentionFilter.Normalize(batch.ToArray(), new(TelegramDatabaseFixture.BotId, "fixture_bot")), default);
    }
    private static async Task<TelegramStreamRecord> PrepareAuthorized(TelegramDatabaseFixture f)
    {
        await f.Pair(); var lease = (await Acquire(f, Guid.NewGuid()))!; await Process(f, lease, []);
        var binding = await f.Bind(f.ManagerId); f.Stream.Snapshot = new(true, lease.Epoch);
        await f.Send(new AttestTelegramAudienceCommand(f.FamilyId, f.ManagerId, [binding]));
        await using var db = f.Open(); var p = await db.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Verified", p.State);
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda"], true, [], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true)));
        return lease;
    }
}
