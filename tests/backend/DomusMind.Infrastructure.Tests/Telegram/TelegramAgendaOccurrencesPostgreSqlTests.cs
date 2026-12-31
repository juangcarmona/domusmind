using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramSharedAgendaPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public Task A_change_to_an_earlier_zone_translates_the_covered_day_using_the_recorded_instant() =>
        AssertCoveredDayIsNotRepeatedAsync("Pacific/Kiritimati", "2026-12-21T18:55:00Z", "09:00", covered: new(2026, 12, 22),
            newTime: "21:00", translated: new(2026, 12, 21), sameDay: "2026-12-21T20:00:00Z", next: "2026-12-22T20:00:00Z");

    [TelegramPostgreSqlFact]
    public Task A_change_to_a_later_zone_translates_the_covered_day_using_the_recorded_instant() =>
        AssertCoveredDayIsNotRepeatedAsync("America/Adak", "2026-12-23T06:55:00Z", "21:00", covered: new(2026, 12, 22),
            newTime: "10:00", translated: new(2026, 12, 23), sameDay: "2026-12-23T09:00:00Z", next: "2026-12-24T09:00:00Z");

    private static async Task AssertCoveredDayIsNotRepeatedAsync(string zone, string before, string at, DateOnly covered,
        string newTime, DateOnly translated, string sameDay, string next)
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = DateTimeOffset.Parse(before);
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await DecideAgainAsync(f, zone);
        var summary = await f.SummaryAsync(at: at);
        await Tick(f, f.Clock.Now.AddMinutes(5).ToString("O"));
        var execution = Assert.IsType<Guid>(await Schedule(f, summary.Id));
        Assert.True(await h.Produce(execution));
        await h.Deliver(execution);
        Assert.Equal(covered, (await Job(f)).LocalDateFence);
        await f.SummaryAsync(publish: false);
        await DecideAgainAsync(f, "Europe/Madrid");
        Assert.Equal(zone, (await Job(f)).TimeZoneId);

        await using var db = f.Open();
        var recorded = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution);
        var dueAtUtc = recorded.DueAtUtc;
        recorded.DueAtUtc = null;
        await db.SaveChangesAsync();
        await RefusedAsync(f, await f.SummaryRequestAsync(at: newTime), "agenda_occurrence_unknown");
        Assert.Equal("Paused", (await Job(f)).State);

        recorded.DueAtUtc = dueAtUtc;
        await db.SaveChangesAsync();
        Assert.Equal(summary.Id, (await f.SummaryAsync(at: newTime)).Id);
        Assert.Equal(translated, (await Job(f)).LocalDateFence);
        Assert.Equal(DateTimeOffset.Parse(next).UtcDateTime, await NextAsync(f));
        await Tick(f, sameDay);
        Assert.Null(await Schedule(f, summary.Id));
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_claimed_send_blocks_a_change_of_zone_without_changing_the_pending_delivery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, summary) = await PublishAtNineAsync(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var execution = Assert.IsType<Guid>(await Schedule(f, summary));
        Assert.True(await h.Produce(execution));
        var entered = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var release = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        f.Messages.DuringSend = async () => { entered.TrySetResult(); await release.Task.WaitAsync(TimeSpan.FromSeconds(15)); };
        var delivery = h.Deliver(execution);
        try
        {
            await entered.Task.WaitAsync(TimeSpan.FromSeconds(10));
            await DecideAgainAsync(f, "Atlantic/Canary");
            await RefusedAsync(f, await f.SummaryRequestAsync(at: "10:00"), "agenda_delivery_in_progress");
            Assert.Equal("Enabled", (await Job(f)).State);
            await using var db = f.Open();
            Assert.Equal("Sending", (await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution)).State);
            Assert.Equal("Sending", (await db.Set<TelegramDeliveryPartRecord>().SingleAsync(x => x.ExecutionId == execution)).State);
        }
        finally { release.TrySetResult(); }
        await delivery;
        await using var settled = f.Open();
        Assert.Equal("Confirmed", (await settled.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == execution)).State);
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_concurrent_scheduler_cannot_claim_the_old_time_after_an_edit_commits()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (_, summary) = await PublishAtNineAsync(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var edit = await f.SummaryRequestAsync(at: "10:00");
        var checkpoint = new AudienceCheckpoint(f);
        var scheduling = Schedule(f, summary);
        try
        {
            await checkpoint.WaitAsync();
            await f.Send(edit);
        }
        finally { checkpoint.Release(); }
        Assert.Null(await scheduling);
        await Tick(f, "2026-12-22T09:00:00Z");
        Assert.NotNull(await Schedule(f, summary));
        await using var db = f.Open();
        Assert.Single(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Two_managers_editing_the_same_state_leave_one_change_and_do_not_repeat_an_uncertain_day()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var (h, summary) = await PublishAtNineAsync(f);
        await MakeSecondManager(f);
        await Tick(f, "2026-12-22T08:00:00Z");
        var execution = Assert.IsType<Guid>(await Schedule(f, summary));
        Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(execution);

        async Task<TelegramMutationResult?> Save(SaveTelegramSharedAgendaCommand candidate)
        {
            try { return await f.Send(candidate); }
            catch (TelegramOperationException error) when (error.Code is "concurrent_or_conflicting_change" or "configuration_changed") { return null; }
        }

        var first = await f.SummaryRequestAsync(at: "10:00");
        var second = first with { UserId = f.MemberId, Request = first.Request with { AtLocal = "10:30" } };
        var attempts = await Task.WhenAll(Save(first), Save(second));
        Assert.Equal(summary, Assert.Single(attempts.OfType<TelegramMutationResult>()).Id);
        var (winner, loser) = attempts[0] is not null ? (first, second) : (second, first);
        Assert.Equal(summary, (await f.Send(winner)).Id);
        await RefusedAsync(f, loser, "configuration_changed");
        Assert.Equal(winner.Request.AtLocal, (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).AtLocal);

        await f.SummaryAsync(publish: false);
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
        await f.SummaryAsync(at: winner.Request.AtLocal);
        await Tick(f, $"2026-12-22T09:{winner.Request.AtLocal[3..]}:00Z");
        Assert.Null(await Schedule(f, summary));
        Assert.Single(f.Messages.Sent);
    }

    private static async Task<(TelegramAnswerHarness Harness, Guid JobId)> PublishAtNineAsync(TelegramDatabaseFixture f)
    {
        f.Clock.Now = DateTimeOffset.Parse("2026-12-22T07:55:00Z");
        var h = await TelegramAnswerHarness.CreateAsync(f);
        return (h, (await f.SummaryAsync()).Id);
    }

    private static async Task DecideAgainAsync(TelegramDatabaseFixture f, string zone)
    {
        await f.WithdrawReadingAsync();
        await f.AllowReadingAsync(zone: zone);
    }

    private static async Task<TelegramPairingRecord> PairingRow(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        return await db.Set<TelegramPairingRecord>().SingleAsync();
    }

    private static async Task<TelegramPublicationJobRecord> Job(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        return await db.Set<TelegramPublicationJobRecord>().SingleAsync();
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

    private static async Task RefusedAsync(TelegramDatabaseFixture f, SaveTelegramSharedAgendaCommand command, string code)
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
