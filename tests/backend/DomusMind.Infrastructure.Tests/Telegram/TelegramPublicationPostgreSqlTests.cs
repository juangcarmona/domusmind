using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramPublicationPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task DisabledByDefaultThenOneConcurrentOccurrencePublishesOnlySharedAgendaWithoutInferenceOrHumanReply()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f);
        Assert.Null(await Schedule(f, id));
        await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        var attempts = await Task.WhenAll(Schedule(f, id), Schedule(f, id));
        var execution = Assert.Single(attempts, x => x is not null)!.Value;
        Assert.True(await h.Produce(execution)); await h.Deliver(execution);
        var sent = Assert.Single(f.Messages.Sent);
        Assert.Null(sent.Reply); Assert.Equal(TelegramDatabaseFixture.ChatId, sent.ChatId);
        Assert.Contains("Trabajo: Agenda familiar", sent.Text); Assert.Contains("Cita compartida", sent.Text);
        Assert.DoesNotContain("SENTINEL", sent.Text); Assert.Equal(0, f.Assistant.Calls);
        Assert.Null(await Schedule(f, id));
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Confirmed", row.State); Assert.Null(row.BindingId); Assert.Null(row.InputCiphertext); Assert.Null(row.ResultCiphertext);
    }
    [TelegramPostgreSqlFact]
    public async Task LateOccurrenceIsRecordedSkippedWithoutReadingHouseholdSourcesAndCannotBeReplayed()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:31:00Z");
        f.Sql.Readers.Clear(); var execution = await Schedule(f, id); Assert.NotNull(execution);
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Skipped", row.State); Assert.Equal("occurrence_expired", row.Reason);
        Assert.Null(await Schedule(f, id)); Assert.Empty(f.Messages.Sent); Assert.Equal(0, f.Assistant.Calls);
        Assert.DoesNotContain(f.Sql.Readers, x => x.Contains("calendar_events", StringComparison.OrdinalIgnoreCase));
    }
    [TelegramPostgreSqlFact]
    public async Task EditCancelsProducedWorkAndRequiresExplicitEnableWithoutResettingDurableDateFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new UpdateTelegramPublicationCommand(f.FamilyId, f.ManagerId, id,
            new("Nuevo nombre", settings.Grant!.Id, true, [], "Europe/Madrid", "10:00", "22:00", "08:00", 2)));
        await h.Deliver(execution); Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Disabled", job.State); Assert.Equal(new DateOnly(2026, 12, 14), job.LocalDateFence);
        var old = await db.Set<TelegramExecutionRecord>().SingleAsync(); Assert.Null(old.ResultCiphertext);
        await Enable(f, id, 3); await Tick(f, "2026-12-14T09:00:00Z"); Assert.Null(await Schedule(f, id));
    }
    [TelegramPostgreSqlFact]
    public async Task DefinitelyRejectedPublicationRetriesSameProtectedResultThreeTimesThenErasesItWithoutReproduction()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true, RetryAfterSeconds: 7);
        for (var attempt = 0; attempt < 4; attempt++)
        {
            await h.Deliver(execution);
            Assert.False(await h.Produce(execution));
            await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
            Assert.Equal(Math.Min(attempt + 1, 3), row.RetryCount);
            if (attempt < 3) { Assert.Equal("Produced", row.State); Assert.NotNull(row.ResultCiphertext); }
            else { Assert.Equal("Failed", row.State); Assert.Null(row.ResultCiphertext); }
            await h.Deliver(execution); Assert.Equal(attempt + 1, f.Messages.Sent.Count);
            await Tick(f, f.Clock.Now.AddMinutes(1).ToString("O"));
        }
        Assert.Single(f.Messages.Sent.Select(x => x.Text).Distinct()); Assert.Equal(0, f.Assistant.Calls);
    }
    [TelegramPostgreSqlFact]
    public async Task AmbiguousPublicationIsNeverResentAndMetadataExpiryDoesNotResetOccurrenceFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown"); await h.Deliver(execution); await h.Deliver(execution);
        Assert.Single(f.Messages.Sent);
        await using var db = f.Open();
        Assert.Equal("Uncertain", (await db.Set<TelegramExecutionRecord>().SingleAsync()).State);
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>(),
            f.Clock.Now.UtcDateTime.AddDays(31), default);
        db.ChangeTracker.Clear(); Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(new DateOnly(2026, 12, 14), (await db.Set<TelegramPublicationJobRecord>().SingleAsync()).LocalDateFence);
    }
    [TelegramPostgreSqlFact]
    public async Task NonManagerCannotCreateAndCurrentDisclosureMustBeAcknowledgedToEnable()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => Create(f, f.MemberId));
        var id = await Create(f);
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, id, new(1, "stale", true))));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, id, new(1, settings.Disclosures.Revision, false))));
    }
    [TelegramPostgreSqlFact]
    public async Task RetryBudgetIsSharedAcrossPartsAndConfirmedPartsAreNeverRepeated()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        await using (var seed = f.Open())
        {
            for (var index = 0; index < 20; index++) seed.CalendarEvents.Add(DomusMind.Domain.Calendar.CalendarEvent.Create(
                DomusMind.Domain.Calendar.CalendarEventId.New(), DomusMind.Domain.Family.FamilyId.From(f.FamilyId),
                DomusMind.Domain.Calendar.ValueObjects.EventTitle.Create($"Plan {index}: " + new string('x', 185)), null,
                DomusMind.Domain.Calendar.ValueObjects.EventTime.Moment(h.Day, new TimeOnly(10, 0)), DomusMind.Domain.Shared.HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime));
            await seed.SaveChangesAsync();
            await seed.SaveCalendarAsync();
        }
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        await using (var db = f.Open()) Assert.Equal(2, await db.Set<TelegramDeliveryPartRecord>().CountAsync());
        f.Messages.DuringSend = () => { f.Messages.Result = f.Messages.Sent.Count == 3
            ? new("Confirmed", "telegram_accepted", 7001) : new("Rejected", "rate_limited", Retryable: true); return Task.CompletedTask; };
        for (var attempt = 0; attempt < 4; attempt++)
        { await h.Deliver(execution); await Tick(f, f.Clock.Now.AddMinutes(1).ToString("O")); }
        Assert.Equal(5, f.Messages.Sent.Count);
        Assert.Equal(3, f.Messages.Sent.Count(x => x.Text == f.Messages.Sent[0].Text));
        await using var check = f.Open(); var result = await check.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal(3, result.RetryCount); Assert.Equal("Failed", result.State); Assert.Equal("partial_failed", result.Reason);
        Assert.Null(result.ResultCiphertext); Assert.Equal(0, f.Assistant.Calls);
    }
    [TelegramPostgreSqlFact]
    public async Task CurrentJobAuthorityRevocationStopsTheReusableResultBeforeSend()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        await f.Send(new PauseTelegramPublicationCommand(f.FamilyId, f.ManagerId, id, 2));
        await h.Deliver(execution); Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync(); Assert.Null(row.ResultCiphertext);
        Assert.Equal("Cancelled", row.State);
    }
    [TelegramPostgreSqlFact]
    public async Task DisclosureChangePausesEnablementBeforeDueAndRestoringTheRouteDoesNotResumeIt()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await Enable(f, id); var original = f.Routes.Targets;
        f.Routes.Targets = [original[0] with { Model = "changed-synthetic-model" }];
        Assert.Null(await Schedule(f, id)); f.Routes.Targets = original;
        await Tick(f, "2026-12-14T08:00:00Z"); Assert.Null(await Schedule(f, id));
        await using var db = f.Open(); var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Paused", job.State); Assert.Equal("disclosures_changed", job.Reason); Assert.Null(job.EnabledRevision);
        Assert.Empty(f.Messages.Sent);
    }
    [TelegramPostgreSqlFact]
    public async Task QuietHoursCancelAnAlreadyProducedOccurrenceRatherThanDeferIt()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new UpdateTelegramPublicationCommand(f.FamilyId, f.ManagerId, id,
            new("Agenda familiar", settings.Grant!.Id, true, [], "Europe/Madrid", "21:50", "22:00", "08:00", 1)));
        await Enable(f, id, 2); await Tick(f, "2026-12-14T20:50:00Z"); var execution = (await Schedule(f, id))!.Value;
        Assert.True(await h.Produce(execution)); await Tick(f, "2026-12-14T21:00:00Z"); await h.Deliver(execution);
        Assert.Empty(f.Messages.Sent); await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Skipped", row.State); Assert.Equal("quiet_hours", row.Reason); Assert.Null(row.ResultCiphertext);
    }
    [TelegramPostgreSqlFact]
    public async Task PublicationRestartClosesLostResultsAndUnknownSendsWithoutReplay()
    {
        foreach (var sending in new[] { false, true })
        {
            await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
            var id = await Create(f); await Enable(f, id); await Tick(f, "2026-12-14T08:00:00Z"); var execution = (await Schedule(f, id))!.Value;
            Assert.True(await h.Produce(execution));
            if (sending)
            {
                await using var seed = f.Open(); var row = await seed.Set<TelegramExecutionRecord>().SingleAsync(); var part = await seed.Set<TelegramDeliveryPartRecord>().SingleAsync();
                row.State = "Sending"; row.ClaimId = Guid.NewGuid(); row.ClaimExpiresAtUtc = f.Clock.Now.UtcDateTime.AddMinutes(2);
                part.State = "Sending"; part.ClaimId = row.ClaimId; part.AttemptCount = 1; await seed.SaveChangesAsync();
            }
            f.Clock.Now = f.Clock.Now.AddSeconds(61); await using var scope = f.Services.CreateAsyncScope();
            var stream = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(TelegramDatabaseFixture.BotId, Guid.NewGuid(), default))!;
            await TelegramExecutionRetention.RecoverAsync(scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>(),
                f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>(), TelegramDatabaseFixture.BotId, stream.Epoch, default);
            Assert.False(await h.Produce(execution)); await h.Deliver(execution); Assert.Empty(f.Messages.Sent);
            await using var check = f.Open(); var closed = await check.Set<TelegramExecutionRecord>().SingleAsync();
            Assert.Equal(sending ? "Uncertain" : "Failed", closed.State); Assert.Null(closed.ResultCiphertext);
            Assert.Equal(new DateOnly(2026, 12, 14), (await check.Set<TelegramPublicationJobRecord>().SingleAsync()).LocalDateFence);
        }
    }
    [TelegramPostgreSqlFact]
    public async Task ActiveJobAuditOutlivesRevokedPairAndGrantAndExpiresOnlyNinetyDaysAfterJobRevocation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = await Create(f); await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        f.Clock.Now = f.Clock.Now.AddDays(91); await using var db = f.Open();
        var bodies = f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>();
        await TelegramExecutionRetention.PurgeAsync(db, bodies, f.Clock.Now.UtcDateTime, default);
        await TelegramIdentityRetention.PurgeAsync(db, f.Clock.Now.UtcDateTime, default); db.ChangeTracker.Clear();
        Assert.Empty(await db.Set<TelegramPairingRecord>().ToListAsync()); Assert.Empty(await db.Set<TelegramReadGrantRecord>().ToListAsync());
        Assert.NotEmpty(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.JobId == id).ToListAsync());
        await f.Send(new RevokeTelegramPublicationCommand(f.FamilyId, f.ManagerId, id, 1));
        await TelegramExecutionRetention.PurgeAsync(db, bodies, f.Clock.Now.UtcDateTime.AddDays(89), default); db.ChangeTracker.Clear();
        Assert.Single(await db.Set<TelegramPublicationJobRecord>().ToListAsync());
        await TelegramExecutionRetention.PurgeAsync(db, bodies, f.Clock.Now.UtcDateTime.AddDays(90), default); db.ChangeTracker.Clear();
        Assert.Empty(await db.Set<TelegramPublicationJobRecord>().ToListAsync()); Assert.Empty(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.JobId == id).ToListAsync());
    }
    private static async Task<Guid> Create(TelegramDatabaseFixture f, Guid? actor = null)
    {
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        return (await f.Send(new CreateTelegramPublicationCommand(f.FamilyId, actor ?? f.ManagerId,
            new("Agenda familiar", settings.Grant!.Id, true, [], "Europe/Madrid", "09:00", "22:00", "08:00")))).Id;
    }
    private static async Task Enable(TelegramDatabaseFixture f, Guid id, long revision = 1)
    {
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, id, new(revision, settings.Disclosures.Revision, true)));
    }
    private static async Task Tick(TelegramDatabaseFixture f, string at)
    {
        f.Clock.Now = DateTimeOffset.Parse(at); await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(s => s.SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }
    private static async Task<Guid?> Schedule(TelegramDatabaseFixture f, Guid id)
    { await using var scope = f.Services.CreateAsyncScope(); return await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(id, default); }
}
