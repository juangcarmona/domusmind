using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>The reminders of Plans in the family group, on PostgreSQL with a simulated Telegram. The household lives in Madrid, one hour after UTC.</summary>
public sealed class TelegramReminderPostgreSqlTests
{
    private static readonly DateOnly Friday = new(2026, 12, 18);

    [TelegramPostgreSqlFact]
    public async Task A_reminder_is_published_once_with_the_Plan_its_time_and_who_takes_part()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120], f.ManagerPersonId);

        await AtAsync(f, "2026-12-18T14:59");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T15:00");
        await AtAsync(f, "2026-12-18T15:01");

        var sent = Assert.Single(f.Messages.Sent);
        Assert.Equal((TelegramDatabaseFixture.ChatId, "Recordatorio: hoy a las 17:00, Dentist\nManager", null), sent);
        Assert.Equal("Confirmed", (await RowsAsync(f)).Single().State);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_passes_at_the_same_time_publish_it_once()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120]);
        await TickAsync(f, "2026-12-18T15:00");

        await Task.WhenAll(RunAsync(f), RunAsync(f), RunAsync(f));

        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_reminder_moves_with_its_Plan_and_a_cancelled_Plan_has_none()
    {
        await using var f = await StartAsync();
        var moved = await PlanAsync(f, "Dentist", new(17, 0), [120]);
        var cancelled = await PlanAsync(f, "Swimming", new(17, 0), [120]);
        await ChangeAsync(f, moved, plan => plan.Reschedule(EventTime.Moment(Friday, new(18, 0))));
        await ChangeAsync(f, cancelled, plan => plan.Cancel());

        await AtAsync(f, "2026-12-18T15:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T16:00");

        Assert.Contains("18:00, Dentist", Assert.Single(f.Messages.Sent).Text);
        await ChangeAsync(f, moved, plan => plan.Reschedule(EventTime.Moment(Friday, new(20, 0))));
        await AtAsync(f, "2026-12-18T18:00");
        Assert.Contains("20:00, Dentist", f.Messages.Sent.Last().Text);
        Assert.Equal(2, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task A_Plan_that_changes_after_its_reminder_was_written_down_is_not_announced_as_it_was()
    {
        await using var f = await StartAsync();
        var plan = await PlanAsync(f, "Dentist", new(17, 0), [120]);
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true);
        await AtAsync(f, "2026-12-18T15:00");
        await ChangeAsync(f, plan, item => item.Cancel());

        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);
        await AtAsync(f, "2026-12-18T15:02");

        Assert.Single(f.Messages.Sent);
        Assert.Equal(("Skipped", "plan_changed"), (await RowsAsync(f)).Select(row => (row.State, row.Reason)).Single());
    }

    [TelegramPostgreSqlFact]
    public async Task In_quiet_hours_it_waits_goes_the_evening_before_or_keeps_the_time_that_an_adult_chose()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(10, 0), [180]);
        await PlanAsync(f, "Train", new(7, 30), [60]);
        await ChangeAsync(f, await PlanAsync(f, "Trip", new(7, 0), [60]), plan => plan.SetReminderTime(60, true));

        await AtAsync(f, "2026-12-17T21:55");
        Assert.Equal("Recordatorio: mañana a las 7:30, Train", f.Messages.Sent.Select(sent => sent.Text).Single());
        await AtAsync(f, "2026-12-18T06:00");
        Assert.Equal("Recordatorio: hoy a las 7:00, Trip", f.Messages.Sent.Last().Text);
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Equal(2, f.Messages.Sent.Count);
        await AtAsync(f, "2026-12-18T08:00");

        Assert.Equal("Recordatorio: hoy a las 10:00, Dentist", f.Messages.Sent.Last().Text);
        Assert.Equal(3, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task After_an_outage_it_is_sent_once_and_says_that_it_is_late_only_if_the_Plan_has_not_started()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120]);
        await PlanAsync(f, "Swimming", new(15, 30), [60]);

        await AtAsync(f, "2026-12-18T16:00");
        await AtAsync(f, "2026-12-18T16:01");

        Assert.Equal("Recordatorio: hoy a las 17:00, Dentist\n(Este recordatorio llega tarde.)", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_late_one_does_not_break_quiet_hours()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(9, 30), [14 * 60]);

        await AtAsync(f, "2026-12-17T23:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T08:00");

        Assert.EndsWith("(Este recordatorio llega tarde.)", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_reminder_set_after_its_own_time_is_not_sent_and_the_first_time_sends_nothing_old()
    {
        await using var f = await StartAsync(look: false);
        await PlanAsync(f, "Old", new(20, 0), [24 * 60]);
        await AtAsync(f, "2026-12-18T12:00");
        await PlanAsync(f, "New", new(20, 0), [24 * 60, 60]);

        await AtAsync(f, "2026-12-18T12:01");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T19:00");

        Assert.Contains("New", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task While_the_group_is_paused_nothing_is_sent_and_afterwards_it_is_sent_late()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120]);
        await PairingAsync(f, "Paused");
        await AtAsync(f, "2026-12-18T15:00");
        Assert.Empty(f.Messages.Sent);

        await PairingAsync(f, "Verified");
        await AtAsync(f, "2026-12-18T15:30");

        Assert.Contains("llega tarde", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Without_the_permission_to_show_the_Agenda_or_with_a_stranger_in_the_group_nothing_is_sent()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120]);
        f.Bot.Count = 3;
        await AtAsync(f, "2026-12-18T15:00");
        Assert.Empty(f.Messages.Sent);

        f.Bot.Count = 2;
        await PairingAsync(f, "Verified");
        await using (var db = f.Open())
            await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.RevokedAtUtc, f.Clock.Now.UtcDateTime));
        await AtAsync(f, "2026-12-18T15:10");

        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task An_uncertain_one_is_never_repeated_and_a_refused_one_is_tried_three_more_times()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "Dentist", new(17, 0), [120]);
        f.Messages.Result = new("Uncertain", "transport_acceptance_unknown");
        await AtAsync(f, "2026-12-18T15:00");
        await AtAsync(f, "2026-12-18T15:01");
        Assert.Single(f.Messages.Sent);

        await PlanAsync(f, "Swimming", new(18, 0), [120]);
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true);
        for (var minute = 0; minute < 8; minute++) await AtAsync(f, $"2026-12-18T16:0{minute}");

        Assert.Equal(5, f.Messages.Sent.Count);
        Assert.Equal(["Failed", "Uncertain"], (await RowsAsync(f)).Select(row => row.State).Order());
    }

    [TelegramPostgreSqlFact]
    public async Task An_all_day_Plan_is_announced_without_a_time_and_in_the_language_of_the_household()
    {
        await using var f = await StartAsync();
        await PlanAsync(f, "School trip", null, [24 * 60]);
        await using (var scope = f.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDbContext>().Database.ExecuteSqlAsync($"UPDATE family.families SET primary_language_code = 'en'");

        await AtAsync(f, "2026-12-17T08:00");

        Assert.Equal("Reminder: tomorrow, School trip", Assert.Single(f.Messages.Sent).Text);
    }

    /// <summary>A verified group that may see the Agenda. Its reminders have been looked at once, on Thursday at noon, unless the test does it.</summary>
    private static async Task<TelegramDatabaseFixture> StartAsync(bool look = true)
    {
        var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        await using (var scope = f.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<FamilyDbContext>().Database.ExecuteSqlAsync($"UPDATE family.families SET time_zone_id = 'Europe/Madrid'");
        await using (var db = f.Open())
            await db.Set<TelegramReadGrantRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.ExpiresAtUtc, x => x.CreatedAtUtc.AddDays(20)));
        if (look) await AtAsync(f, "2026-12-16T12:00");
        return f;
    }

    private static async Task<CalendarEventId> PlanAsync(TelegramDatabaseFixture f, string title, TimeOnly? time, int[] reminders, params Guid[] people)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        var plan = CalendarEvent.Create(CalendarEventId.New(), FamilyId.From(f.FamilyId), EventTitle.Create(title), null,
            time is { } at ? EventTime.Moment(Friday, at) : EventTime.Day(Friday), HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime);
        foreach (var minutes in reminders) plan.AddReminder(minutes);
        foreach (var person in people) plan.AddParticipant(MemberId.From(person));
        db.Set<CalendarEvent>().Add(plan);
        await db.SaveChangesAsync();
        return plan.Id;
    }

    private static async Task ChangeAsync(TelegramDatabaseFixture f, CalendarEventId id, Action<CalendarEvent> change)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        change(await db.Set<CalendarEvent>().SingleAsync(plan => plan.Id == id));
        await db.SaveChangesAsync();
    }

    private static async Task PairingAsync(TelegramDatabaseFixture f, string state)
    {
        await using var db = f.Open();
        await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.State, state));
    }

    private static async Task<List<TelegramReminderRecord>> RowsAsync(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        return await db.Set<TelegramReminderRecord>().ToListAsync();
    }

    /// <summary>Moves the clock to a time in Madrid, with the receiver alive, and lets the bot look at the reminders.</summary>
    private static async Task AtAsync(TelegramDatabaseFixture f, string madrid)
    {
        await TickAsync(f, madrid);
        await RunAsync(f);
    }

    private static async Task TickAsync(TelegramDatabaseFixture f, string madrid)
    {
        f.Clock.Now = DateTimeOffset.Parse(madrid + ":00+01:00", System.Globalization.CultureInfo.InvariantCulture);
        await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set.SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }

    private static async Task RunAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var pairing = await scope.ServiceProvider.GetRequiredService<DomusMindDbContext>().Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        await scope.ServiceProvider.GetRequiredService<TelegramReminders>().RunAsync(pairing.Id, default);
    }
}
