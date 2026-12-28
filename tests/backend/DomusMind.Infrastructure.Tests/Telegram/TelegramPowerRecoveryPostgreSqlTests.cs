using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramPowerRecoveryPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task FirstFreshQuestionAfterTheOutageIsAnsweredWithoutAnotherVerification()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(s =>
            s.SetProperty(x => x.ExpiresAtUtc, f.Clock.Now.UtcDateTime.AddDays(1)));
        var before = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var lease = await Acquire(f, f.Process.Id);
        var resumed = new TelegramAnswerHarness(f, lease);
        var question = await resumed.Mention("@fixture_bot ¿Qué toca hoy?", 501);
        Assert.True(await resumed.Produce(question));
        await resumed.Deliver(question);
        var after = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("Verified", after.State); Assert.Equal(before.Generation, after.Generation);
        Assert.Equal(before.AttestedAtUtc, after.AttestedAtUtc);
        Assert.Equal("Confirmed", (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == question)).State);
        Assert.Contains("Agenda", f.Messages.Sent.Last().Text);
    }

    [TelegramPostgreSqlFact]
    public async Task SixHourOutageAndDelayedChecksPreserveAuthorityScheduleAndFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pair = await db.Set<TelegramPairingRecord>().SingleAsync();
        var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync();
        grant.ExpiresAtUtc = null;
        var job = Job(f, pair, grant, "Enabled", null);
        db.Add(job); await db.SaveChangesAsync();
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var lease = await Acquire(f);
        Assert.Equal(0, lease.NextOffset);
        f.Clock.Now = f.Clock.Now.AddMinutes(15);
        await using (var scope = f.Services.CreateAsyncScope())
            Assert.Null(await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(job.Id, default));
        db.ChangeTracker.Clear();
        Assert.Equal("Enabled", (await db.Set<TelegramPublicationJobRecord>().SingleAsync()).State);
        await Recover(f, lease);
        db.ChangeTracker.Clear();
        var current = await db.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Verified", current.State); Assert.Equal(pair.Generation, current.Generation);
        Assert.Equal(pair.AttestedAtUtc, current.AttestedAtUtc);
        var kept = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Enabled", kept.State); Assert.Equal(job.Revision, kept.Revision);
        Assert.Equal(job.LocalDateFence, kept.LocalDateFence);
        Assert.Equal(grant.Revision, (await db.Set<TelegramReadGrantRecord>().SingleAsync()).Revision);
    }

    [TelegramPostgreSqlFact]
    public async Task TemporaryTransportFailureRetriesWithoutManagerIntervention()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        await TelegramAnswerHarness.CreateAsync(f);
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var lease = await Acquire(f);
        f.Bot.BeforeCall = () => throw new TelegramTransportUnavailableException();
        await Recover(f, lease);
        await using var db = f.Open();
        var waiting = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("RecoveryPending", waiting.State);
        f.Bot.BeforeCall = null;
        await Recover(f, lease);
        var recovered = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("Verified", recovered.State); Assert.Equal(waiting.Generation, recovered.Generation);
    }

    [TelegramPostgreSqlFact]
    public async Task NetworkFaultAndASecondCrashResumeTheSameRecovery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await using (var scope = f.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .FaultAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, "receiver_unavailable", default);
        f.Clock.Now = f.Clock.Now.AddHours(6);
        await Acquire(f);
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var second = await Acquire(f);
        await Recover(f, second);
        await using var db = f.Open();
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task AlreadyPausedLegacyInstallationRecoversOnlyPreviouslyActiveAuthority()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pair = await db.Set<TelegramPairingRecord>().SingleAsync();
        var old = pair.Generation;
        var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync();
        grant.ExpiresAtUtc = null;
        var auto = Job(f, pair, grant, "Paused", "audience_unverified");
        var manual = Job(f, pair, grant, "Paused", "manager_paused"); manual.IsSharedAgendaSchedule = false;
        var revoked = new TelegramReadGrantRecord { Id = Guid.NewGuid(), PairingId = pair.Id,
            FamilyId = f.FamilyId, PairingGeneration = old, AuthorizerUserId = f.ManagerId,
            ExpiresAtUtc = f.Clock.Now.UtcDateTime.AddDays(1), RevokedAtUtc = f.Clock.Now.UtcDateTime };
        var expired = new TelegramReadGrantRecord { Id = Guid.NewGuid(), PairingId = pair.Id,
            FamilyId = f.FamilyId, PairingGeneration = old, AuthorizerUserId = f.ManagerId,
            ExpiresAtUtc = f.Clock.Now.UtcDateTime.AddSeconds(-1) };
        pair.State = "Paused"; pair.Reason = "receiver_restarted"; pair.Generation++;
        pair.FamilyActionAuthorizerUserId = f.ManagerId; pair.FamilyActionConsentGeneration = old;
        pair.DocumentAnswerAuthorizerUserId = f.ManagerId; pair.DocumentAnswerConsentGeneration = old;
        db.AddRange(auto, manual, revoked, expired); await db.SaveChangesAsync();
        f.Clock.Now = f.Clock.Now.AddHours(6);
        var lease = await Acquire(f); await Recover(f, lease);
        db.ChangeTracker.Clear();
        var recovered = await db.Set<TelegramPairingRecord>().SingleAsync();
        Assert.Equal("Verified", recovered.State); Assert.Equal(old + 1, recovered.Generation);
        Assert.Equal(old + 1, recovered.FamilyActionConsentGeneration);
        Assert.Equal(old + 1, recovered.DocumentAnswerConsentGeneration);
        Assert.Equal(old + 1, (await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == grant.Id)).PairingGeneration);
        Assert.Equal(old, (await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == revoked.Id)).PairingGeneration);
        Assert.Equal(old, (await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == expired.Id)).PairingGeneration);
        var resumed = await db.Set<TelegramPublicationJobRecord>().SingleAsync(x => x.Id == auto.Id);
        Assert.Equal("Enabled", resumed.State); Assert.Equal(resumed.Revision, resumed.EnabledRevision);
        Assert.Equal(auto.LocalDateFence, resumed.LocalDateFence);
        Assert.Equal("Paused", (await db.Set<TelegramPublicationJobRecord>().SingleAsync(x => x.Id == manual.Id)).State);
        Assert.Equal("manager_paused", (await db.Set<TelegramPublicationJobRecord>().SingleAsync(x => x.Id == manual.Id)).Reason);
        var revision = recovered.Revision;
        await Recover(f, lease);
        db.ChangeTracker.Clear();
        Assert.Equal(revision, (await db.Set<TelegramPairingRecord>().SingleAsync()).Revision);
    }

    [TelegramPostgreSqlFact]
    public async Task SameEpochNetworkRecoveryDefersADueOccurrenceInsteadOfConsumingIt()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var pair = await db.Set<TelegramPairingRecord>().SingleAsync();
        var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync(); grant.ExpiresAtUtc = null;
        var job = Job(f, pair, grant, "Enabled", null);
        job.AtLocal = TimeOnly.FromDateTime(f.Clock.Now.UtcDateTime.AddHours(1));
        job.QuietStart = new(0, 0); job.QuietEnd = new(0, 0);
        db.Add(job); await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .FaultAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, "receiver_unavailable", default);
        // Polling is back, but current roster verification has not completed yet.
        await h.Process([]);
        Assert.Null(await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(job.Id, default));
        db.ChangeTracker.Clear();
        var deferred = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Enabled", deferred.State); Assert.Equal(job.LocalDateFence, deferred.LocalDateFence);
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        await Recover(f, h.Lease);
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).State);
    }

    [TelegramPostgreSqlFact]
    public async Task ManualPauseAndConflictingReceiverNeverBecomeTechnicalRecovery()
    {
        foreach (var reason in new[] { "manager_paused", "identity_revoked", "membership_changed", "receiver_conflict" })
        {
            await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
            await TelegramAnswerHarness.CreateAsync(f);
            await using var db = f.Open();
            await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(s => s.SetProperty(x => x.State, "Paused")
                .SetProperty(x => x.Reason, reason));
            f.Clock.Now = f.Clock.Now.AddDays(2);
            var lease = await Acquire(f); await Recover(f, lease);
            db.ChangeTracker.Clear();
            var pair = await db.Set<TelegramPairingRecord>().SingleAsync();
            Assert.Equal("Paused", pair.State); Assert.Equal(reason, pair.Reason);
        }
    }

    [TelegramPostgreSqlFact]
    public async Task OutageLongerThanTelegramRetentionChecksCurrentRosterAndResetsWeekOldCursor()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(new FakeTelegramUpdates(), recoverAfterRestart: true);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await h.Mention("@fixture_bot ¿Qué toca hoy?");
        f.Clock.Now = f.Clock.Now.AddDays(8);
        var lease = await Acquire(f); Assert.Equal(0, lease.NextOffset);
        await Recover(f, lease);
        await using var db = f.Open();
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
    }

    private static TelegramPublicationJobRecord Job(TelegramDatabaseFixture f, TelegramPairingRecord pair,
        TelegramReadGrantRecord grant, string state, string? reason) => new()
        {
            Id = Guid.NewGuid(), PairingId = pair.Id, FamilyId = f.FamilyId, GrantId = grant.Id,
            IsSharedAgendaSchedule = true, State = state, Reason = reason, Revision = 3,
            EnabledRevision = state == "Enabled" ? 3 : null, PairingGeneration = grant.PairingGeneration,
            GrantRevision = grant.Revision, AuthorizedByUserId = f.ManagerId,
            DisclosedRouteRevision = grant.DisclosedRouteRevision, TimeZoneId = "Europe/Madrid",
            AtLocal = new(9, 0), QuietStart = new(22, 0), QuietEnd = new(8, 0),
            LocalDateFence = new(2026, 12, 13), CreatedByUserId = f.ManagerId,
            CreatedAtUtc = f.Clock.Now.UtcDateTime, EnabledAtUtc = f.Clock.Now.UtcDateTime
        };

    private static async Task<TelegramStreamRecord> Acquire(TelegramDatabaseFixture f, Guid? owner = null)
    {
        await using var db = f.Open();
        return (await new TelegramStreamStore(db, f.Clock, Options.Create(new TelegramOptions
            { RecoverVerifiedAudienceAfterRestart = true })).AcquireAsync(TelegramDatabaseFixture.BotId, owner ?? Guid.NewGuid(), default))!;
    }

    private static async Task Recover(TelegramDatabaseFixture f, TelegramStreamRecord lease)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>();
        await db.Set<TelegramStreamRecord>().Where(x => x.OwnerId == lease.OwnerId)
            .ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60)));
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
            new(TelegramDatabaseFixture.BotId, "fixture_bot"), lease.OwnerId, lease.Epoch, [], default);
        await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);
    }
}
