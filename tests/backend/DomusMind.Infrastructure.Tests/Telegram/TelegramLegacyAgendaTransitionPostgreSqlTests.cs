using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramSharedAgendaPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Read_consent_preserves_a_legacy_send_already_being_authorized_by_the_scheduler()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, legacy) = await LegacyAtNine(f);
        var originalPair = await PairingRow(f);
        var original = await Job(f, legacy);
        var reads = await Request(f, publish: false);
        f.Bot.Count = 3;
        var direct = await Assert.ThrowsAsync<TelegramOperationException>(() =>
            f.Send(reads with { Request = reads.Request with { Publish = true } }));
        Assert.Equal("agenda_publication_already_enabled", direct.Code);
        Assert.Equal(originalPair.Revision, (await PairingRow(f)).Revision);
        f.Bot.Count = 2;
        await Tick(f, "2026-12-22T08:00:00Z");
        var checkpoint = new AudienceCheckpoint(f);
        var scheduling = Schedule(f, legacy);
        try
        {
            await checkpoint.WaitAsync();
            var view = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "10:00"));
            Assert.Equal(legacy, view.LegacyPublication?.Id);
            Assert.Equal("09:00", view.LegacyPublication?.AtLocal);
            Assert.Equal("Europe/Madrid", view.LegacyPublication?.TimeZone);
            Assert.Equal(new DateTime(2026, 12, 22, 9, 0, 0, DateTimeKind.Utc), view.NextAtUtc);
            await f.Send(reads);
            Assert.Equal(original.Revision, (await Job(f, legacy)).Revision);
            Assert.Equal(original.GrantId, (await Job(f, legacy)).GrantId);
            Assert.Equal(originalPair.Revision, (await PairingRow(f)).Revision);
        }
        finally { checkpoint.Release(); }
        var execution = Assert.IsType<Guid>(await scheduling);
        Assert.True(await h.Produce(execution));
        await h.Deliver(execution);
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Confirmed_replacement_retains_uncertain_occurrence_and_two_managers_cannot_duplicate_it()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, legacy) = await LegacyAtNine(f);
        await MakeSecondManager(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var previous = Assert.IsType<Guid>(await Schedule(f, legacy));
        Assert.True(await h.Produce(previous));
        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(previous);
        var old = await Job(f, legacy);
        var request = await ReplaceRequest(f, "10:00");
        await RefusedAsync(f, request with { Request = request.Request with { ConfirmReplacement = false } },
            "legacy_agenda_confirmation_required");
        await RefusedAsync(f, request with { Request = request.Request with { ExpectedLegacyRevision = old.Revision - 1 } },
            "configuration_changed");
        Assert.Equal("Enabled", (await Job(f, legacy)).State);

        async Task<TelegramMutationResult?> Replace(ReplaceTelegramAgendaPublicationCommand candidate)
        {
            try { return await f.Send(candidate); }
            catch (TelegramOperationException error) when (error.Code == "configuration_changed") { return null; }
        }

        var second = request with { UserId = f.MemberId, Request = request.Request with { AtLocal = "10:30" } };
        var attempts = await Task.WhenAll(Replace(request), Replace(second));
        var result = Assert.Single(attempts.OfType<TelegramMutationResult>());
        var winner = attempts[0] is not null ? request : second;
        var loser = attempts[0] is not null ? second : request;
        var at = winner.Request.AtLocal;
        Assert.Equal(result.Id, (await f.Send(winner)).Id);
        await RefusedAsync(f, loser, "configuration_changed");
        await using var db = f.Open();
        var prior = await Job(f, legacy);
        Assert.Equal("Revoked", prior.State);
        Assert.Equal("legacy_agenda_replaced", prior.Reason);
        Assert.Equal(old.GrantId, prior.GrantId);
        Assert.Equal(previous, prior.LastExecutionId);
        Assert.Equal(old.LocalDateFence, prior.LocalDateFence);
        var issued = await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.ExpiresAtUtc == null);
        Assert.Equal(TelegramSharedAgenda.Capabilities, issued.CapabilitiesJson);
        Assert.NotEqual(old.GrantId, issued.Id);
        Assert.Null((await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == old.GrantId)).RevokedAtUtc);
        Assert.Equal(1, await db.Set<TelegramPublicationJobRecord>().CountAsync(x => x.State == "Enabled"));
        Assert.Equal("Uncertain", (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == previous)).State);

        var snapshot = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.True(snapshot.Publishing);
        var minute = at == "10:30" ? 30 : 0;
        Assert.Equal(new DateTime(2026, 12, 23, 9, minute, 0, DateTimeKind.Utc), snapshot.NextAtUtc);
        var paused = await f.Send(await Request(f, publish: false, at: at, acknowledge: false));
        Assert.Equal(result.Id, paused.Id);
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
        Assert.Equal("Revoked", (await Job(f, legacy)).State);
        await Tick(f, "2026-12-22T08:00:04Z");
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7002);
        var manual = await h.Mention("@fixture_bot ¿Qué hay hoy?");
        Assert.True(await h.Produce(manual));
        await h.Deliver(manual);
        Assert.Contains("DomusMind", f.Messages.Sent.Last().Text);
        Assert.Equal(0, f.Assistant.Calls);

        await f.Send(await Request(f, publish: true, at: at, acknowledge: false));
        await Tick(f, $"2026-12-22T09:{minute:00}:00Z");
        Assert.Null(await Schedule(f, result.Id));
        Assert.Null(await Schedule(f, legacy));
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Single(await db.Set<TelegramExecutionRecord>().Where(x => x.JobId != null).ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task A_claimed_send_blocks_replacement_without_changing_the_pending_delivery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, legacy) = await LegacyAtNine(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var execution = Assert.IsType<Guid>(await Schedule(f, legacy));
        Assert.True(await h.Produce(execution));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Messages.DuringSend = async () => { entered.TrySetResult(); await release.Task.WaitAsync(TimeSpan.FromSeconds(15)); };
        var delivery = h.Deliver(execution);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            var request = await ReplaceRequest(f, "10:00");
            var snapshot = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "10:00"));
            Assert.Equal("legacy_agenda_delivery_in_progress", snapshot.LegacyTransitionBlock);
            Assert.Null(snapshot.NextAtUtc);
            await RefusedAsync(f, request, "legacy_agenda_delivery_in_progress");
            Assert.Equal("Enabled", (await Job(f, legacy)).State);
            await using var db = f.Open();
            Assert.Equal("Sending", (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution)).State);
            Assert.Equal("Sending", (await db.Set<TelegramDeliveryPartRecord>().SingleAsync(x => x.ExecutionId == execution)).State);
            Assert.Single(await db.Set<TelegramPublicationJobRecord>().ToListAsync());
        }
        finally { release.TrySetResult(); }
        await delivery;
        await using var settled = f.Open();
        Assert.Equal("Confirmed", (await settled.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution)).State);
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_concurrent_scheduler_cannot_claim_the_old_slot_after_replacement_commits()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (_, legacy) = await LegacyAtNine(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var request = await ReplaceRequest(f, "10:00");
        var checkpoint = new AudienceCheckpoint(f);
        var scheduling = Schedule(f, legacy);
        TelegramMutationResult summary;
        try
        {
            await checkpoint.WaitAsync();
            summary = await f.Send(request);
        }
        finally { checkpoint.Release(); }
        Assert.Null(await scheduling);
        await Tick(f, "2026-12-22T09:00:00Z");
        Assert.NotNull(await Schedule(f, summary.Id));
        await using var db = f.Open();
        Assert.Equal(summary.Id, (await db.Set<TelegramExecutionRecord>().SingleAsync()).JobId);
    }

    [TelegramPostgreSqlFact]
    public async Task Multiple_enabled_legacy_publications_refuse_selection_and_keep_all_the_jobs()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (_, legacy) = await LegacyAtNine(f);
        var command = await ReplaceRequest(f, "10:00");
        var other = await EnableLegacy(f, "Europe/Madrid", "Otro envío sintético");
        var view = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "10:00"));
        Assert.Equal("multiple_legacy_agenda_publications", view.LegacyTransitionBlock);
        Assert.Null(view.LegacyPublication);
        await RefusedAsync(f, command, "multiple_legacy_agenda_publications");
        Assert.Equal("Enabled", (await Job(f, legacy)).State);
        Assert.Equal("Enabled", (await Job(f, other)).State);
    }

    [TelegramPostgreSqlFact]
    public async Task A_legacy_day_from_another_zone_is_translated_using_the_recorded_instant()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, legacy) = await LegacyAtNine(f, "Pacific/Kiritimati", "2026-12-21T18:55:00Z");
        await Tick(f, "2026-12-21T19:00:00Z");
        var execution = Assert.IsType<Guid>(await Schedule(f, legacy));
        Assert.True(await h.Produce(execution));
        await h.Deliver(execution);
        var old = await Job(f, legacy);
        Assert.Equal(new DateOnly(2026, 12, 22), old.LocalDateFence);
        await using var db = f.Open();
        var journal = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution);
        var knownInstant = journal.DueAtUtc;
        journal.DueAtUtc = null;
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        var candidate = await ReplaceRequest(f, "21:00");
        await RefusedAsync(f, candidate, "legacy_agenda_occurrence_unknown");
        Assert.Equal("Enabled", (await Job(f, legacy)).State);
        journal.DueAtUtc = knownInstant;
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        var moved = await f.Send(candidate);
        Assert.Equal(new DateOnly(2026, 12, 21), (await Job(f, moved.Id)).LocalDateFence);
        Assert.Equal(old.LocalDateFence, (await Job(f, legacy)).LocalDateFence);
        Assert.Equal(new DateTime(2026, 12, 22, 20, 0, 0, DateTimeKind.Utc),
            (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).NextAtUtc);
    }

    [TelegramPostgreSqlFact]
    public Task Replacement_translates_a_paused_summary_in_a_different_zone() =>
        AssertPausedSummaryIsNotRepeatedAsync(replaceLegacy: true);

    [TelegramPostgreSqlFact]
    public Task Resuming_a_summary_after_a_zone_change_does_not_repeat_the_consumed_day() =>
        AssertPausedSummaryIsNotRepeatedAsync(replaceLegacy: false);

    private static async Task AssertPausedSummaryIsNotRepeatedAsync(bool replaceLegacy)
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, _) = await LegacyAtNine(f, "America/Adak", "2026-12-23T06:55:00Z");
        await SetHouseholdZone(f, "America/Adak");
        var summary = await f.Send(await ReplaceRequest(f, "21:00"));
        await Tick(f, "2026-12-23T07:00:00Z");
        var execution = Assert.IsType<Guid>(await Schedule(f, summary.Id));
        Assert.True(await h.Produce(execution));
        await h.Deliver(execution);
        var used = await Job(f, summary.Id);
        Assert.Equal(new DateOnly(2026, 12, 22), used.LocalDateFence);
        await f.Send(new PauseTelegramPublicationCommand(f.FamilyId, f.ManagerId, summary.Id, used.Revision));

        await SetHouseholdZone(f);
        // Renewing only the read consent must retain the zone that gave the stored date its meaning.
        await f.Send(await Request(f, publish: false, at: "10:00"));
        Assert.Equal("America/Adak", (await Job(f, summary.Id)).TimeZoneId);
        if (replaceLegacy)
            await EnableLegacy(f, "Europe/Madrid", "Otro envío sintético");

        await using var db = f.Open();
        var recorded = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution);
        var dueAtUtc = recorded.DueAtUtc;
        recorded.DueAtUtc = null;
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();

        var preview = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "10:00"));
        Assert.Null(preview.NextAtUtc);
        if (replaceLegacy)
        {
            Assert.Equal("legacy_agenda_occurrence_unknown", preview.LegacyTransitionBlock);
            await RefusedAsync(f, await ReplaceRequest(f, "10:00"), "legacy_agenda_occurrence_unknown");
            Assert.NotNull((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).LegacyPublication);
        }
        else
        {
            var enable = await Request(f, publish: true, at: "10:00");
            var error = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(enable));
            Assert.Equal("legacy_agenda_occurrence_unknown", error.Code);
        }

        recorded.DueAtUtc = dueAtUtc;
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        var expectedNext = new DateTime(2026, 12, 24, 9, 0, 0, DateTimeKind.Utc);
        Assert.Equal(expectedNext,
            (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId, "10:00"))).NextAtUtc);
        var updated = replaceLegacy ? await f.Send(await ReplaceRequest(f, "10:00"))
            : await f.Send(await Request(f, publish: true, at: "10:00"));
        Assert.Equal(summary.Id, updated.Id);
        Assert.Equal(new DateOnly(2026, 12, 23), (await Job(f, summary.Id)).LocalDateFence);
        Assert.Equal(expectedNext, (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).NextAtUtc);
        await Tick(f, "2026-12-23T09:00:00Z");
        Assert.Null(await Schedule(f, summary.Id));
        Assert.Single(f.Messages.Sent);
    }

    private static async Task<(TelegramAnswerHarness Harness, Guid JobId)> LegacyAtNine(TelegramDatabaseFixture f,
        string zone = "Europe/Madrid", string before = "2026-12-22T07:55:00Z")
    {
        f.Clock.Now = DateTimeOffset.Parse(before);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await SetHouseholdZone(f);
        return (h, await EnableLegacy(f, zone, "Día del Jersey horrible (sintético)"));
    }

    private static async Task<Guid> EnableLegacy(TelegramDatabaseFixture f, string zone, string name)
    {
        var read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var legacy = await f.Send(new CreateTelegramPublicationCommand(f.FamilyId, f.ManagerId,
            new(name, read.Grant!.Id, true, [], zone, "09:00", "22:00", "08:00")));
        await f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, legacy.Id,
            new(1, read.Disclosures.Revision, true)));
        return legacy.Id;
    }

    private static async Task<ReplaceTelegramAgendaPublicationCommand> ReplaceRequest(TelegramDatabaseFixture f, string at)
    {
        var agenda = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var pairing = await PairingRow(f);
        var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
        return new(f.FamilyId, f.ManagerId, new(pairing.Id, pairing.Generation, agenda.LegacyPublication!.Id,
            agenda.LegacyPublication.Revision, agenda.GrantRevision, agenda.JobRevision, disclosure,
            !agenda.ConsentCurrent, true, at, agenda.GrantId, agenda.JobId));
    }

    private static async Task<TelegramPairingRecord> PairingRow(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        return await db.Set<TelegramPairingRecord>().SingleAsync();
    }

    private static async Task<TelegramPublicationJobRecord> Job(TelegramDatabaseFixture f, Guid id)
    {
        await using var db = f.Open();
        return await db.Set<TelegramPublicationJobRecord>().SingleAsync(x => x.Id == id);
    }

    private static async Task MakeSecondManager(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync(x => x.Id == new FamilyId(f.FamilyId));
        var member = family.Members.Single(x => x.AuthUserId == f.MemberId);
        family.UpdateMember(member.Id, member.Name, member.Role, true, member.BirthDate, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
    }

    private static async Task RefusedAsync(TelegramDatabaseFixture f, ReplaceTelegramAgendaPublicationCommand command, string code)
    {
        var error = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(command));
        Assert.Equal(code, error.Code);
    }

    private sealed class AudienceCheckpoint
    {
        private int _calls;
        private readonly TaskCompletionSource _entered = new(TaskCreationOptions.RunContinuationsAsynchronously);
        private readonly TaskCompletionSource _resume = new(TaskCreationOptions.RunContinuationsAsynchronously);

        public AudienceCheckpoint(TelegramDatabaseFixture f) => f.Bot.DuringCount = async () =>
        {
            if (Interlocked.Increment(ref _calls) != 1) return;
            _entered.TrySetResult();
            await _resume.Task.WaitAsync(TimeSpan.FromSeconds(15));
        };

        public Task WaitAsync() => _entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
        public void Release() => _resume.TrySetResult();
    }
}
