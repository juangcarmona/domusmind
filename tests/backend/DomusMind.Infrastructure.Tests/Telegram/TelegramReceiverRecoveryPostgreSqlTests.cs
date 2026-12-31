using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReceiverRecoveryPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task RestartRenewsOnlyEvidenceAndPreservesConsentJobAndOccurrence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var execution = await h.Mention("@fixture_bot ¿Qué toca hoy?");
        await using var initial = f.Open();
        var pair = await initial.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        var grant = await initial.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        var jobId = Guid.NewGuid();
        initial.Add(new TelegramPublicationJobRecord { Id = jobId, PairingId = pair.Id, FamilyId = f.FamilyId,
            GrantId = grant.Id, State = "Enabled", Revision = 3, EnabledRevision = 3,
            GrantRevision = grant.Revision, PairingGeneration = pair.Generation,
            AuthorizedByUserId = f.ManagerId, DisclosedRouteRevision = grant.DisclosedRouteRevision,
            LocalDateFence = new(2026, 12, 13), CreatedByUserId = f.ManagerId, CreatedAtUtc = f.Clock.Now.UtcDateTime });
        await initial.SaveChangesAsync();
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var owner = Guid.NewGuid();
        var replacement = await Acquire(f, owner);
        Assert.NotNull(replacement); Assert.Equal(101, replacement.NextOffset);
        initial.ChangeTracker.Clear();
        Assert.Equal("RecoveryPending", (await initial.Set<TelegramPairingRecord>().SingleAsync()).State);
        await using (var scope = f.Services.CreateAsyncScope())
        {
            Assert.Null(await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(jobId, default));
            await TelegramExecutionRetention.RecoverAsync(scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>(),
                scope.ServiceProvider.GetRequiredService<ITelegramTransientBodies>(), TelegramDatabaseFixture.BotId, replacement.Epoch, default);
        }
        await PollAndRecover(f, replacement);
        initial.ChangeTracker.Clear();
        var recovered = await initial.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Verified", recovered.State); Assert.Equal(pair.Generation, recovered.Generation);
        Assert.Equal(pair.AttestedAtUtc, recovered.AttestedAtUtc); Assert.Equal(replacement.Epoch, recovered.EvidenceEpoch);
        var kept = await initial.Set<TelegramReadGrantRecord>().SingleAsync();
        Assert.Equal(grant.Id, kept.Id); Assert.Equal(grant.Revision, kept.Revision);
        var job = await initial.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Enabled", job.State); Assert.Equal(3, job.Revision); Assert.Equal(new DateOnly(2026, 12, 13), job.LocalDateFence);
        var old = await initial.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution);
        Assert.Equal("Failed", old.State); Assert.Null(old.InputCiphertext);
        Assert.Null(await Acquire(f, Guid.NewGuid()));
    }

    [TelegramPostgreSqlFact]
    public async Task ChangedOrUncertainAuthorityCannotRecover()
    {
        foreach (var change in new[] { "third-party", "binding-revoked", "manager-disabled", "public-destination", "bot-demoted" })
            await CannotRecover(change);
    }

    private static async Task CannotRecover(string change)
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
        await TelegramAnswerHarness.CreateAsync(f);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var lease = (await Acquire(f, Guid.NewGuid()))!;
        switch (change)
        {
            case "third-party": f.Bot.Count = 3; break;
            case "public-destination": f.Bot.IsPublic = true; break;
            case "bot-demoted": f.Bot.IsAdmin = false; break;
            case "binding-revoked":
                await f.Send(new RevokeTelegramIdentityCommand(f.FamilyId, f.ManagerId)); break;
            case "manager-disabled":
                await using (var db = f.Open())
                    await db.AuthUsers.Where(x => x.UserId == f.ManagerId).ExecuteUpdateAsync(s => s.SetProperty(x => x.IsDisabled, true));
                break;

        }
        await PollAndRecover(f, lease);
        await using var verify = f.Open();
        Assert.Equal("Paused", (await verify.Set<TelegramPairingRecord>().SingleAsync()).State);
        if (change != "third-party") return;
        await new TelegramAnswerHarness(f, lease).Process([TelegramIngressPrivacyTests.Update("@fixture_bot agenda de hoy",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: 580, sent: f.Clock.Now.UtcDateTime)]);
        Assert.False(await verify.Set<TelegramExecutionRecord>().AnyAsync(x => x.UpdateId == 580));
        Assert.Equal("audience_changed", (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!.Reason);
    }

    [TelegramPostgreSqlFact]
    public async Task PriorHumanPauseIsNeverResurrected()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
        await TelegramAnswerHarness.CreateAsync(f);
        await using (var db = f.Open())
            await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused").SetProperty(x => x.Reason, "manager_paused"));
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var lease = (await Acquire(f, Guid.NewGuid()))!;
        await PollAndRecover(f, lease);
        await using var verify = f.Open();
        Assert.Equal("Paused", (await verify.Set<TelegramPairingRecord>().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task ConflictsAndFutureEvidenceRemainBlocked()
    {
        foreach (var mode in new[] { "fault", "future" })
        {
            await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
            await TelegramAnswerHarness.CreateAsync(f);
            if (mode == "fault")
            {
                await using var scope = f.Services.CreateAsyncScope();
                await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                    .FaultAsync(TelegramDatabaseFixture.BotId, f.Process.Id, 1, "receiver_conflict", default);
            }
            if (mode == "future")
            {
                await using var clockSkew = f.Open();
                await clockSkew.Set<TelegramStreamRecord>().ExecuteUpdateAsync(s =>
                    s.SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime.AddMinutes(10)));
            }
            f.Clock.Now = f.Clock.Now.AddSeconds(61);
            await using var db = f.Open();
            var store = new TelegramStreamStore(db, f.Clock);
            Assert.NotNull(await store.AcquireAsync(TelegramDatabaseFixture.BotId, Guid.NewGuid(), default));
            db.ChangeTracker.Clear();
            Assert.Equal("Paused", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
        }
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationDuringExternalRosterCheckWinsAgainstRecovery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
        await TelegramAnswerHarness.CreateAsync(f);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var lease = (await Acquire(f, Guid.NewGuid()))!;
        f.Bot.DuringCount = async () =>
        {
            f.Bot.DuringCount = null;
            await f.Send(new RevokeTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        };
        await PollAndRecover(f, lease);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Paused", pairing.State); Assert.Equal("identity_revoked", pairing.Reason);
    }

    [TelegramPostgreSqlFact]
    public async Task InterruptedRevalidationResumesWithoutLosingExistingConsent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates());
        await TelegramAnswerHarness.CreateAsync(f);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var first = (await Acquire(f, Guid.NewGuid()))!;
        await using (var scope = f.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
                new(TelegramDatabaseFixture.BotId, "fixture_bot"), first.OwnerId, first.Epoch, [], default);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var second = (await Acquire(f, Guid.NewGuid()))!;
        await PollAndRecover(f, second);
        await using var db = f.Open();
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task HostedWorkerDrainsFullBatchBeforeRestoringAudienceAfterRestart()
    {
        var updates = new RecoveryPolling();
        await using var f = await TelegramDatabaseFixture.CreateAsync(updates);
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await harness.Mention("@fixture_bot ¿Qué toca hoy?");
        using var old = new TelegramIngressWorker(f.Services.GetRequiredService<IServiceScopeFactory>(), f.Clock,
            f.Process, Microsoft.Extensions.Logging.Abstractions.NullLogger<TelegramIngressWorker>.Instance);
        await old.StartAsync(default);
        Assert.Equal(101, await updates.NextPoll());
        await updates.Queue([]); Assert.Equal(101, await updates.NextPoll());
        await old.StopAsync(default);
        f.Clock.Now = f.Clock.Now.AddHours(6);
        using var replacement = new TelegramIngressWorker(f.Services.GetRequiredService<IServiceScopeFactory>(), f.Clock,
            new TelegramProcessIdentity(), Microsoft.Extensions.Logging.Abstractions.NullLogger<TelegramIngressWorker>.Instance);
        await replacement.StartAsync(default);
        try
        {
            Assert.Equal(101, await updates.NextPoll());
            await updates.Queue(Enumerable.Range(101, 100).Select(id => TelegramIngressPrivacyTests.Update(
                "ordinary synthetic text", updateId: id, sent: f.Clock.Now.UtcDateTime)).ToArray());
            Assert.Equal(201, await updates.NextPoll());
            await using var db = f.Open();
            Assert.Equal("RecoveryPending", (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).State);
            await updates.Queue([]); Assert.Equal(201, await updates.NextPoll());
            Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).State);
            Assert.Equal(2, (await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync()).Epoch);
        }
        finally { await replacement.StopAsync(default); }
    }

    private sealed class RecoveryPolling : ITelegramUpdates
    {
        private readonly System.Threading.Channels.Channel<System.Text.Json.JsonElement[]> batches =
            System.Threading.Channels.Channel.CreateUnbounded<System.Text.Json.JsonElement[]>();
        private readonly System.Threading.Channels.Channel<long> offsets = System.Threading.Channels.Channel.CreateUnbounded<long>();
        public Task<bool> HasWebhookAsync(CancellationToken ct) => Task.FromResult(false);
        public async Task<System.Text.Json.JsonElement[]> PollAsync(long offset, CancellationToken ct)
        {
            await offsets.Writer.WriteAsync(offset, ct);
            return await batches.Reader.ReadAsync(ct);
        }
        public async Task<long> NextPoll()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(15));
            return await offsets.Reader.ReadAsync(timeout.Token);
        }
        public ValueTask Queue(System.Text.Json.JsonElement[] batch) => batches.Writer.WriteAsync(batch);
    }

    private static async Task<TelegramStreamRecord?> Acquire(TelegramDatabaseFixture f, Guid owner)
    {
        await using var db = f.Open();
        return await new TelegramStreamStore(db, f.Clock).AcquireAsync(TelegramDatabaseFixture.BotId, owner, default);
    }

    private static async Task PollAndRecover(TelegramDatabaseFixture f, TelegramStreamRecord lease)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>();
        var store = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        // Refresh lease only in this isolated harness when simulating an expired recovery deadline.
        await db.Set<TelegramStreamRecord>().Where(x => x.OwnerId == lease.OwnerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60)));
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(TelegramDatabaseFixture.BotId, "fixture_bot"), lease.OwnerId, lease.Epoch, [], default);
        await new TelegramReceiverRecovery(db, store, scope.ServiceProvider.GetRequiredService<TelegramAudiencePolicy>(), f.Clock)
            .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);
    }
}
