using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Modules.Chats.Contracts;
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
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).Publishing);
        await using (var before = f.Open()) Assert.Empty(await before.Set<TelegramPublicationJobRecord>().ToListAsync());
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var attempts = await Task.WhenAll(Schedule(f, id), Schedule(f, id));
        var execution = Assert.Single(attempts, x => x is not null)!.Value;
        Assert.True(await h.Produce(execution)); await h.Deliver(execution);
        var sent = Assert.Single(f.Messages.Sent);
        Assert.Null(sent.Reply); Assert.Equal(TelegramDatabaseFixture.ChatId, sent.ChatId);
        Assert.Contains("Trabajo: Agenda compartida", sent.Text); Assert.Contains("Cita compartida", sent.Text);
        Assert.DoesNotContain("SENTINEL", sent.Text);
        Assert.Null(await Schedule(f, id));
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Confirmed", row.State); Assert.Null(row.BindingId); Assert.Null(row.InputCiphertext); Assert.Null(row.ResultCiphertext);
    }
    [TelegramPostgreSqlFact]
    public async Task LateOccurrenceIsRecordedSkippedWithoutReadingHouseholdSourcesAndCannotBeReplayed()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:31:00Z");
        f.Sql.Readers.Clear(); var execution = await Schedule(f, id); Assert.NotNull(execution);
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Skipped", row.State); Assert.Equal("occurrence_expired", row.Reason);
        Assert.Null(await Schedule(f, id)); Assert.Empty(f.Messages.Sent);
        Assert.DoesNotContain(f.Sql.Readers, x => x.Contains("calendar_events", StringComparison.OrdinalIgnoreCase));
    }
    [TelegramPostgreSqlFact]
    public async Task EditCancelsProducedWorkWithoutResettingDurableDateFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        await f.SummaryAsync(at: "10:00");
        await h.Deliver(execution); Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal(new TimeOnly(10, 0), job.AtLocal); Assert.Equal(new DateOnly(2026, 12, 14), job.LocalDateFence);
        var old = await db.Set<TelegramExecutionRecord>().SingleAsync(); Assert.Equal("Cancelled", old.State); Assert.Null(old.ResultCiphertext);
        await Tick(f, "2026-12-14T09:00:00Z"); Assert.Null(await Schedule(f, id));
    }
    [TelegramPostgreSqlFact]
    public async Task DefinitelyRejectedPublicationRetriesSameProtectedResultThreeTimesThenErasesItWithoutReproduction()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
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
        Assert.Single(f.Messages.Sent.Select(x => x.Text).Distinct());
    }
    [TelegramPostgreSqlFact]
    public async Task AmbiguousPublicationIsNeverResentAndMetadataExpiryDoesNotResetOccurrenceFence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown"); await h.Deliver(execution); await h.Deliver(execution);
        Assert.Single(f.Messages.Sent);
        await using var db = f.Open();
        var uncertain = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Uncertain", uncertain.State); Assert.Null(uncertain.ResultCiphertext);
        Assert.Equal("Uncertain", (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).LastState);
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>(),
            f.Clock.Now.UtcDateTime.AddDays(31), default);
        db.ChangeTracker.Clear(); Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(new DateOnly(2026, 12, 14), (await db.Set<TelegramPublicationJobRecord>().SingleAsync()).LocalDateFence);
    }
    [TelegramPostgreSqlFact]
    public async Task AnOutsiderStopsAnswersAndTheSummaryUntilAManagerConfirmsTheGroup()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        f.Bot.Count = 3;

        await h.Deliver(execution);
        await h.Process([TelegramIngressPrivacyTests.Update("@fixture_bot agenda de hoy", new[] { new { type = "mention", offset = 0, length = 12 } },
            updateId: 570, sent: f.Clock.Now.UtcDateTime)]);
        f.Bot.Count = 2; await Tick(f, "2026-12-15T08:00:00Z");
        Assert.Null(await Schedule(f, id));

        Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(x => x.UpdateId == 570));
        var shown = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        Assert.Equal(("Paused", "audience_changed"), (shown.State, shown.Reason));
    }
    [TelegramPostgreSqlFact]
    public async Task OnlyAManagerStartsTheSummaryAndOnlyUnderTheCurrentDecisionAndDisclosure()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var request = await f.SummaryRequestAsync();
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(request with { UserId = f.MemberId }));
        await Refused(request with { Request = request.Request with { DisclosureRevision = "stale" } }, "disclosures_changed");
        await f.WithdrawReadingAsync();
        await Refused(await f.SummaryRequestAsync(), "consent_review_required");
        await f.AllowReadingAsync(capabilities: ["Agenda"]);
        await Refused(await f.SummaryRequestAsync(), "consent_review_required");
        await using var db = f.Open(); Assert.Empty(await db.Set<TelegramPublicationJobRecord>().ToListAsync());

        async Task Refused(SaveTelegramSharedAgendaCommand command, string code) =>
            Assert.Equal(code, (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(command))).Code);
    }
    [TelegramPostgreSqlFact]
    public async Task RetryBudgetIsSharedAcrossPartsAndConfirmedPartsAreNeverRepeated()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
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
        Assert.Null(result.ResultCiphertext);
    }
    [TelegramPostgreSqlFact]
    public async Task CurrentJobAuthorityRevocationStopsTheReusableResultBeforeSend()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        await f.SummaryAsync(publish: false);
        await h.Deliver(execution); Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync(); Assert.Null(row.ResultCiphertext);
        Assert.Equal("Cancelled", row.State);
    }
    [TelegramPostgreSqlFact]
    public async Task DisclosureChangePausesEnablementBeforeDueAndRestoringTheRouteDoesNotResumeIt()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; var original = f.Models.Models;
        f.Models.Models = [original[0] with { Model = "changed-synthetic-model" }];
        Assert.Null(await Schedule(f, id)); f.Models.Models = original;
        await Tick(f, "2026-12-14T08:00:00Z"); Assert.Null(await Schedule(f, id));
        await using var db = f.Open(); var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
        Assert.Equal("Paused", job.State); Assert.Equal("disclosures_changed", job.Reason); Assert.Null(job.EnabledRevision);
        Assert.Empty(f.Messages.Sent);
    }
    [TelegramPostgreSqlFact]
    public async Task ASummaryThatQuietHoursStopIsPreparedAgainAndSentOnceWhenTheyEnd()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync(at: "21:50")).Id; await Tick(f, "2026-12-14T20:50:00Z");
        var stopped = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(stopped));
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true, RetryAfterSeconds: 600);
        await h.Deliver(stopped);
        await Tick(f, "2026-12-14T21:00:01Z"); await h.Deliver(stopped);
        Assert.Null(await Schedule(f, id));
        await using (var db = f.Open())
        {
            Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
            db.CalendarEvents.Add(DomusMind.Domain.Calendar.CalendarEvent.Create(
                DomusMind.Domain.Calendar.CalendarEventId.New(), DomusMind.Domain.Family.FamilyId.From(f.FamilyId),
                DomusMind.Domain.Calendar.ValueObjects.EventTitle.Create("Added during the night"), null,
                DomusMind.Domain.Calendar.ValueObjects.EventTime.Moment(new(2026, 12, 15), new TimeOnly(10, 0)),
                DomusMind.Domain.Shared.HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime));
            await db.SaveCalendarAsync();
        }

        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);
        await Tick(f, "2026-12-15T07:00:00Z");
        var morning = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(morning)); await h.Deliver(morning);

        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Contains("Added during the night", f.Messages.Sent[1].Text);
        Assert.Null(await Schedule(f, id));
        await using var after = f.Open();
        var row = await after.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal(("Confirmed", new DateOnly(2026, 12, 14)), (row.State, row.ScheduledLocalDate!.Value));
        Assert.Equal(new DateOnly(2026, 12, 14), (await after.Set<TelegramPublicationJobRecord>().SingleAsync()).LocalDateFence);
    }
    [TelegramPostgreSqlFact]
    public async Task ASummaryFollowsTheQuietHoursThatAManagerChanges()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync(at: "21:30")).Id;
        await using (var db = f.Open())
        {
            (await db.Families.SingleAsync(family => family.Id == DomusMind.Domain.Family.FamilyId.From(f.FamilyId))).SetQuietHours(new(21, 0), new(8, 30));
            await db.SaveFamiliesAsync();
        }
        await Tick(f, "2026-12-14T20:30:00Z"); Assert.Null(await Schedule(f, id));
        Assert.Equal(DateTime.Parse("2026-12-15T07:30:00Z").ToUniversalTime(), (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).NextAtUtc);
        await Tick(f, "2026-12-15T07:30:00Z"); Assert.NotNull(await Schedule(f, id));
    }
    [TelegramPostgreSqlFact]
    public async Task AnUncertainSummaryIsNotRepeatedAfterQuietHours()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync(at: "21:59")).Id; await Tick(f, "2026-12-14T20:59:00Z");
        var execution = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown"); await h.Deliver(execution);
        await Tick(f, "2026-12-14T21:01:00Z"); await h.Deliver(execution);
        await Tick(f, "2026-12-15T07:00:00Z"); Assert.Null(await Schedule(f, id));
        Assert.Single(f.Messages.Sent);
    }
    [TelegramPostgreSqlFact]
    public async Task TheManagerIsToldOnceAboutAMissedSummaryAndSendsItOnceMoreThatDay()
    {
        var notices = new Notices();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddSingleton<IChatPublications>(notices).AddScoped<TelegramSummaryNotices>());
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:31:00Z"); Assert.NotNull(await Schedule(f, id));

        await TellAsync(f); await TellAsync(f);
        var told = Assert.Single(notices.Sent);
        Assert.Equal((f.FamilyId, f.ManagerId), (told.HouseholdId, told.RecipientUserId));
        Assert.Equal("El resumen diario de la Agenda no se envió al grupo de Telegram. DomusMind no estaba disponible a su hora. Puedes enviarlo hoy: abre Ajustes de la familia → Telegram y pulsa Enviar ahora.", told.Text);

        var shown = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId)); Assert.True(shown.CanRetry);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => RetryAsync(f, f.MemberId, shown.JobRevision!.Value));
        await Tick(f, "2026-12-14T15:00:00Z"); await RetryAsync(f, f.ManagerId, shown.JobRevision!.Value);
        var retried = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(retried)); await h.Deliver(retried);
        Assert.Contains("Cita compartida", Assert.Single(f.Messages.Sent).Text);
        Assert.Null(await Schedule(f, id));
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).CanRetry);
        await Tick(f, "2026-12-15T08:00:00Z"); Assert.NotNull(await Schedule(f, id));
    }
    [TelegramPostgreSqlFact]
    public async Task ARetryIsOneHasThirtyMinutesAndEndsWithTheDayOrWithQuietHours()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:31:00Z"); Assert.NotNull(await Schedule(f, id));
        var revision = (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).JobRevision!.Value;
        await Tick(f, "2026-12-14T21:30:00Z"); await RefusedAsync();
        await Tick(f, "2026-12-14T20:45:00Z"); await RetryAsync(f, f.ManagerId, revision);
        await Tick(f, "2026-12-14T21:00:00Z"); Assert.NotNull(await Schedule(f, id));
        await using (var db = f.Open()) Assert.Equal(("Skipped", "quiet_hours"), await db.Set<TelegramExecutionRecord>().Select(x => new ValueTuple<string, string?>(x.State, x.Reason)).SingleAsync());
        await Tick(f, "2026-12-14T20:55:00Z"); await RefusedAsync();

        await Tick(f, "2026-12-15T08:31:00Z"); Assert.NotNull(await Schedule(f, id));
        await Tick(f, "2026-12-15T10:00:00Z"); await RetryAsync(f, f.ManagerId, revision);
        await Tick(f, "2026-12-15T10:31:00Z"); Assert.NotNull(await Schedule(f, id));
        await Tick(f, "2026-12-16T08:00:00Z"); await RefusedAsync();
        Assert.Empty(f.Messages.Sent);

        async Task RefusedAsync() => Assert.Equal("summary_retry_unavailable",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => RetryAsync(f, f.ManagerId, revision))).Code);
    }
    [TelegramPostgreSqlFact]
    public async Task ASentUncertainOrStoppedSummaryIsNotRetriedAndAStopByTheSystemIsTold()
    {
        var notices = new Notices();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services => services.AddSingleton<IChatPublications>(notices).AddScoped<TelegramSummaryNotices>());
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z");
        var uncertain = (await Schedule(f, id))!.Value; Assert.True(await h.Produce(uncertain));
        f.Messages.Result = new("Uncertain", "transport_unknown"); await h.Deliver(uncertain);
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).CanRetry);
        await TellAsync(f); Assert.Empty(notices.Sent);

        f.Models.Models = [f.Models.Models[0] with { Model = "changed-synthetic-model" }];
        await Schedule(f, id); await Tick(f, "2026-12-14T22:00:00Z"); await TellAsync(f);
        Assert.Empty(notices.Sent);
        await Tick(f, "2026-12-15T07:00:00Z"); await TellAsync(f);
        Assert.Contains("Ha cambiado el modelo que usa el bot.", Assert.Single(notices.Sent).Text);
    }
    private static async Task TellAsync(TelegramDatabaseFixture f)
    { await using var scope = f.Services.CreateAsyncScope(); await scope.ServiceProvider.GetRequiredService<TelegramSummaryNotices>().DeliverAsync(default); }
    private static Task RetryAsync(TelegramDatabaseFixture f, Guid user, long revision) => f.Send(new RetryTelegramSummary.Command(f.FamilyId, user, revision));
    private sealed class Notices : IChatPublications
    {
        public List<AgentNotice> Sent { get; } = [];
        public Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken) => Task.FromResult(Sent.Any(x => x.DeliveryKey == deliveryKey));
        public Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken) { Sent.Add(notice); return Task.FromResult(NoticeOutcome.Delivered); }
    }
    [TelegramPostgreSqlFact]
    public async Task PublicationRestartClosesLostResultsAndUnknownSendsWithoutReplay()
    {
        foreach (var sending in new[] { false, true })
        {
            await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
            var id = (await f.SummaryAsync()).Id; await Tick(f, "2026-12-14T08:00:00Z"); var execution = (await Schedule(f, id))!.Value;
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
    public async Task DisconnectingEndsTheSummaryAndItsAuditExpiresNinetyDaysLater()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        var id = (await f.SummaryAsync()).Id; await f.Send(new DisconnectTelegramGroupCommand(f.FamilyId, f.ManagerId));
        await using var db = f.Open(); var disconnected = f.Clock.Now.UtcDateTime;
        Assert.Equal("Revoked", (await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleAsync()).State);
        var bodies = f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>();
        await TelegramExecutionRetention.PurgeAsync(db, bodies, disconnected.AddDays(89), default); db.ChangeTracker.Clear();
        Assert.Single(await db.Set<TelegramPublicationJobRecord>().ToListAsync());
        Assert.NotEmpty(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.JobId == id).ToListAsync());
        await TelegramExecutionRetention.PurgeAsync(db, bodies, disconnected.AddDays(91), default); db.ChangeTracker.Clear();
        Assert.Empty(await db.Set<TelegramPublicationJobRecord>().ToListAsync()); Assert.Empty(await db.Set<TelegramSecurityAuditRecord>().Where(x => x.JobId == id).ToListAsync());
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
