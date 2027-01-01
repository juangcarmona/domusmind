using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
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

/// <summary>Plan and routine reminders in Madrid on PostgreSQL with simulated Telegram.</summary>
public sealed class TelegramReminderPostgreSqlTests
{
    private static readonly DateOnly Friday = new(2026, 12, 18);

    [Theory]
    [InlineData("de", "Erinnerung")]
    [InlineData("en", "Reminder")]
    [InlineData("es", "Recordatorio")]
    [InlineData("fr", "Rappel")]
    [InlineData("it", "Promemoria")]
    [InlineData("ja", "リマインダー")]
    [InlineData("zh", "提醒")]
    public void The_group_reminder_uses_the_household_language(string language, string label)
    {
        var reminder = new DomusMind.Modules.Calendar.Contracts.PlanReminderOccurrence(Guid.NewGuid(), 0, false,
            "Reading", Friday.ToDateTime(new(17, 0)), true, Friday.ToDateTime(new(16, 0)), []);
        var text = TelegramReminderText.Write(reminder, ["Mira"], reminder.SentAt, false, language);
        Assert.StartsWith(label, text);
        Assert.Contains("17:00", text);
        Assert.Contains("Reading", text);
        Assert.Contains("Mira", text);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_unchanged_days_each_keep_their_approved_reminder()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Dance", new(8, 0), new(60), daily: true);
        await using (var db = f.OpenTasks())
        {
            var routine = await db.Routines.SingleAsync();
            var thursday = Friday.AddDays(-1);
            foreach (var date in new[] { thursday, Friday })
            {
                routine.Move(date, thursday, date, new(8, 0));
                routine.ApproveQuietHours(date);
                await db.SaveChangesAsync();
            }
        }
        await AtAsync(f, "2026-12-16T21:55");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T07:00");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Equal(2, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_approved_moved_days_each_notify_at_their_own_hour()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Dance", new(10, 0), new(60), daily: true);
        await using (var db = f.OpenTasks())
        {
            var routine = await db.Routines.SingleAsync();
            var thursday = Friday.AddDays(-1);
            routine.Move(thursday, thursday, thursday, new(8, 0), new(11, 0));
            routine.ApproveQuietHours(thursday);
            routine.Move(Friday, thursday, Friday, new(8, 0));
            routine.ApproveQuietHours(Friday);
            await db.SaveChangesAsync();
        }
        await using (var db = f.OpenTasks())
        {
            var routine = await db.Routines.SingleAsync();
            var thursday = Friday.AddDays(-1);
            routine.Move(thursday, thursday, thursday, new(8, 0), new(11, 30));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-16T21:55");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T07:00");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Equal(2, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task A_confirmed_reminder_survives_a_move_beyond_the_retention_window()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Dance", new(17, 0), new(60));
        await AtAsync(f, "2026-12-18T16:00");
        Assert.Single(f.Messages.Sent);
        var destination = Friday.AddDays(401);
        await using (var db = f.OpenTasks())
        {
            (await db.Routines.SingleAsync()).Move(Friday, Friday, destination, new(17, 0));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, $"{destination:yyyy-MM-dd}T15:59");
        await AtAsync(f, $"{destination:yyyy-MM-dd}T16:00");
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_changed_hour_does_not_inherit_the_previous_quiet_hours_permission()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Dance", new(8, 0), new(60, AtItsOwnTime: true, OwnTimeDate: Friday));
        await using (var db = f.OpenTasks())
        {
            (await db.Routines.SingleAsync()).Move(Friday, Friday, Friday, new(6, 0));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Contains("6:00, Dance", Assert.Single(f.Messages.Sent).Text);
        await AtAsync(f, "2026-12-18T05:00");
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task The_moved_reminder_survives_a_pause_over_the_original_day()
    {
        await using var f = await StartAsync();
        var original = Friday.AddDays(-1);
        await RoutineAsync(f, "Dance", new(17, 0), new(60), original);
        await using (var db = f.OpenTasks())
        {
            var routine = await db.Routines.SingleAsync();
            routine.Move(original, original, Friday, new(18, 0));
            routine.Pause(original, Friday);
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Contains("18:00, Dance", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_moved_routine_notifies_on_the_new_day_even_beyond_the_last_regular_day()
    {
        await using var f = await StartAsync();
        var thursday = Friday.AddDays(-1);
        await RoutineAsync(f, "Dance", new(17, 0), new(60), thursday);
        await using (var db = f.OpenTasks())
        {
            (await db.Routines.SingleAsync()).Move(thursday, thursday, Friday, new(18, 0));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-17T16:00");
        await AtAsync(f, "2026-12-18T16:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Contains("18:00, Dance", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_occurrences_on_the_same_day_each_notify_once_at_the_fixed_time()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Dance", new(10, 0), new(At: new(9, 0)), daily: true);
        var thursday = Friday.AddDays(-1);
        await using (var db = f.OpenTasks())
        {
            var routine = await db.Routines.SingleAsync();
            routine.Move(thursday, thursday, Friday, new(11, 0));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-17T09:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T09:00");
        await AtAsync(f, "2026-12-18T09:01");
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Contains(f.Messages.Sent, x => x.Text.Contains("10:00, Dance"));
        Assert.Contains(f.Messages.Sent, x => x.Text.Contains("11:00, Dance"));
    }

    [TelegramPostgreSqlFact]
    public async Task The_repeated_hour_cannot_restart_a_rate_limited_reminder()
    {
        await using var f = await AutumnAsync();
        await QuietAsync(f, new(22, 0), new(1, 0));
        await RoutineAsync(f, "Walk", new(10, 0), new(At: new(2, 30)), new(2026, 10, 25));
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true, RetryAfterSeconds: 3600);
        await AtUtcAsync(f, "2026-10-25T00:30Z");
        var first = Assert.Single(await RowsAsync(f));
        Assert.Equal(1, first.RetryCount);
        await AtUtcAsync(f, "2026-10-25T00:59Z");
        await AtUtcAsync(f, "2026-10-25T01:00Z");
        await AtUtcAsync(f, "2026-10-25T01:30Z");
        Assert.Single(f.Messages.Sent);
        var row = Assert.Single(await RowsAsync(f));
        Assert.Equal(first.QueuedAtUtc, row.QueuedAtUtc);
        Assert.Equal(1, row.RetryCount);
        Assert.Equal("Skipped", row.State);
    }

    [TelegramPostgreSqlFact]
    public async Task Twenty_waiting_reminders_leave_room_for_an_authorized_early_call()
    {
        await using var f = await StartAsync();
        for (var i = 0; i < 20; i++)
            await RoutineAsync(f, $"Lesson {i}", new(10, 0), new(At: new(21, 0), PreviousDay: true));
        await RoutineAsync(f, "Train", new(7, 0), new(At: new(6, 0), AtItsOwnTime: true, OwnTimeDate: Friday));
        await AtAsync(f, "2026-12-17T23:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T06:00");
        Assert.Contains("7:00, Train", Assert.Single(f.Messages.Sent).Text);
        await AtAsync(f, "2026-12-18T08:00");
        Assert.Equal(21, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Midnight_quiet_hours_keep_an_untimed_reminder_on_the_previous_evening()
    {
        await using var f = await StartAsync();
        await QuietAsync(f, new(0, 0), new(8, 0));
        await RoutineAsync(f, "Reading", null, new(At: new(7, 0)));
        await AtAsync(f, "2026-12-16T23:55");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T23:55");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Resuming_in_the_second_hour_cannot_notify_after_the_first_start()
    {
        await using var f = await AutumnAsync();
        var date = new DateOnly(2026, 10, 25);
        await RoutineAsync(f, "Walk", new(2, 45), new(At: new(2, 30), AtItsOwnTime: true, OwnTimeDate: date), date);
        await AtUtcAsync(f, "2026-10-25T00:20Z");
        await AtUtcAsync(f, "2026-10-25T01:35Z");
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_missed_exception_waits_for_the_end_of_quiet_hours()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", new(10, 0), new(At: new(6, 0), AtItsOwnTime: true, OwnTimeDate: Friday));
        await AtAsync(f, "2026-12-18T05:55");
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T08:00");
        Assert.Contains("llega tarde", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_two_minute_window_allows_the_previous_evening_reminder()
    {
        await using var f = await StartAsync();
        await QuietAsync(f, new(22, 0), new(21, 58));
        await RoutineAsync(f, "Reading", null, new(At: new(7, 0)));
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T21:58");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_confirmed_annual_reminder_survives_a_401_day_lead_and_an_edit()
    {
        await using var f = await StartAsync();
        var date = Friday.AddDays(401);
        await using (var db = f.OpenTasks())
        {
            var schedule = RoutineSchedule.Yearly(date.Month, [date.Day], new(17, 0)).WithReminder(new(577440));
            db.Routines.Add(Routine.Create(RoutineId.New(), FamilyId.From(f.FamilyId), RoutineName.Create("Festival"),
                RoutineScope.Household, HexColor.From("#AABBCC"), schedule, null, [], f.Clock.Now.UtcDateTime, Friday.AddDays(-2)));
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Single(f.Messages.Sent);
        await using (var db = f.OpenTasks())
        {
            var item = await db.Routines.SingleAsync();
            item.Update(item.Name, item.Scope, item.Color, item.Schedule.WithReminder(new(60)), null, [], Friday);
            await db.SaveChangesAsync();
        }
        await AtAsync(f, $"{date:yyyy-MM-dd}T15:00");
        await AtAsync(f, $"{date:yyyy-MM-dd}T16:00");
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_change_of_quiet_hours_during_the_group_check_blocks_delivery()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Walk", new(8, 30), new(At: new(21, 0), PreviousDay: true));
        await AtAsync(f, "2026-12-17T20:59");
        var checks = 0;
        f.Bot.DuringCount = async () =>
        {
            if (++checks == 2) await QuietAsync(f, new(21, 0), new(8, 0));
        };
        await AtAsync(f, "2026-12-17T21:00");
        Assert.True(checks >= 2);
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T08:00");
        Assert.Contains("llega tarde", Assert.Single(f.Messages.Sent).Text);
    }

    private static async Task QuietAsync(TelegramDatabaseFixture f, TimeOnly start, TimeOnly end)
    {
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<FamilyDbContext>();
        (await db.Families.SingleAsync(x => x.Id == FamilyId.From(f.FamilyId))).SetQuietHours(start, end);
        await db.SaveChangesAsync();
    }

    private static async Task<TelegramDatabaseFixture> AutumnAsync()
    {
        var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = new DateTimeOffset(2026, 10, 24, 10, 0, 0, TimeSpan.Zero);
        await TelegramAnswerHarness.CreateAsync(f);
        await AtUtcAsync(f, "2026-10-24T10:00Z");
        return f;
    }

    private static async Task AtUtcAsync(TelegramDatabaseFixture f, string instant)
    {
        await TickAsync(f, DateTimeOffset.Parse(instant, System.Globalization.CultureInfo.InvariantCulture));
        await RunAsync(f);
    }

    [TelegramPostgreSqlFact]
    public async Task A_quiet_hours_exception_cannot_repeat_on_the_next_day()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", new(10, 0), new(At: new(7, 0), AtItsOwnTime: true, OwnTimeDate: Friday), daily: true);
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-19T07:00");
        Assert.Single(f.Messages.Sent);
        await AtAsync(f, "2026-12-19T08:00");
        Assert.Equal(2, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Twenty_postponed_retries_do_not_block_a_Plan()
    {
        await using var f = await StartAsync();
        for (var i = 0; i < 20; i++) await RoutineAsync(f, $"Lesson {i}", new(17, 0), new(60));
        await PlanAsync(f, "Dentist", new(16, 30), [20]);
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true);
        await AtAsync(f, "2026-12-18T16:00");
        Assert.Equal(20, f.Messages.Sent.Count);
        await using (var db = f.OpenTasks())
        {
            foreach (var item in await db.Routines.Include("_targetMembers").ToListAsync())
                item.Update(item.Name, item.Scope, item.Color, RoutineSchedule.Daily(new(18, 0)).WithReminder(new(60)),
                    null, item.TargetMemberIds, Friday);
            await db.SaveChangesAsync();
        }
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);
        await AtAsync(f, "2026-12-18T16:10");
        Assert.Contains("Dentist", f.Messages.Sent.Last().Text);
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Equal(41, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task A_spring_clock_gap_does_not_lose_a_reminder_before_the_start()
    {
        await using var f = await StartAsync(look: false);
        await using (var scope = f.Services.CreateAsyncScope())
        {
            var db = scope.ServiceProvider.GetRequiredService<FamilyDbContext>();
            (await db.Families.SingleAsync(x => x.Id == FamilyId.From(f.FamilyId))).SetQuietHours(new(22, 0), new(1, 0));
            await db.SaveChangesAsync();
        }
        await RoutineAsync(f, "Walk", new(3, 30), new(60), new(2027, 3, 28));
        await AtAsync(f, "2027-03-28T01:59");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2027-03-28T02:00");
        await AtAsync(f, "2027-03-28T02:01");
        Assert.Contains("3:30, Walk", Assert.Single(f.Messages.Sent).Text);
        Assert.Contains("llega tarde", f.Messages.Sent.Single().Text);
    }

    [TelegramPostgreSqlFact]
    public async Task An_untimed_previous_morning_choice_uses_the_evening_before_the_activity()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", null, new(At: new(7, 0), PreviousDay: true));
        await AtAsync(f, "2026-12-16T21:55");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public Task A_skip_during_the_group_check_stops_a_stale_retry() => ChangeDuringGroupCheckAsync(skip: true);

    [TelegramPostgreSqlFact]
    public Task An_edit_during_the_group_check_stops_a_stale_retry() => ChangeDuringGroupCheckAsync(skip: false);

    private static async Task ChangeDuringGroupCheckAsync(bool skip)
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", new(17, 0), new(60));
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true);
        await AtAsync(f, "2026-12-18T16:00");
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);
        f.Bot.DuringCount = async () =>
        {
            await using var db = f.OpenTasks();
            var routine = await db.Routines.Include("_targetMembers").SingleAsync();
            if (skip) routine.SetSkipped(Friday, Friday, true);
            else routine.Update(routine.Name, routine.Scope, routine.Color, RoutineSchedule.Daily(new(18, 0)).WithReminder(new(60)),
                null, routine.TargetMemberIds, Friday);
            await db.SaveChangesAsync();
        };
        await AtAsync(f, "2026-12-18T16:02");
        Assert.Single(f.Messages.Sent);
        Assert.Equal("Skipped", Assert.Single(await RowsAsync(f)).State);
        f.Bot.DuringCount = null;
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Equal(skip ? 1 : 2, f.Messages.Sent.Count);
        if (!skip) Assert.Contains("18:00, Reading", f.Messages.Sent.Last().Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_late_evening_choice_for_an_untimed_routine_uses_the_previous_evening()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", null, new(At: new(23, 0)));
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_timed_routine_waits_until_quiet_hours_end_and_a_skipped_day_stays_silent()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", new(10, 0), new(180));
        await RoutineAsync(f, "Skipped", new(10, 0), new(180));
        await using (var db = f.OpenTasks())
        {
            var skipped = (await db.Routines.ToListAsync()).Single(item => item.Name.Value == "Skipped");
            skipped.SetSkipped(Friday, Friday, true);
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-18T07:00");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T08:00");
        Assert.Equal("Recordatorio: hoy a las 10:00, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_fixed_time_on_the_previous_day_is_sent_once_even_after_an_edit()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", null, new(At: new(18, 0), PreviousDay: true));
        await AtAsync(f, "2026-12-17T18:00");
        await using (var db = f.OpenTasks())
        {
            var item = await db.Routines.Include("_targetMembers").SingleAsync();
            item.Update(item.Name, item.Scope, item.Color, RoutineSchedule.Daily(new(17, 0)).WithReminder(new(60)),
                null, item.TargetMemberIds, Friday);
            await db.SaveChangesAsync();
        }
        await AtAsync(f, "2026-12-18T16:00");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task The_repeated_hour_after_the_clocks_change_does_not_repeat_a_reminder()
    {
        await using var f = await AutumnAsync();
        await RoutineAsync(f, "Walk", new(10, 0), new(At: new(2, 30), AtItsOwnTime: true, OwnTimeDate: new(2026, 10, 25)), new(2026, 10, 25));
        // Madrid 02:30 occurs first at 00:30 UTC, then again at 01:30 UTC.
        await AtUtcAsync(f, "2026-10-25T00:30Z");
        Assert.Single(f.Messages.Sent);
        await AtUtcAsync(f, "2026-10-25T00:59Z");
        await AtUtcAsync(f, "2026-10-25T01:30Z");
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_routines_on_the_last_day_are_each_sent_once_across_worker_restarts()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Climbing", new(17, 0), new(60));
        await RoutineAsync(f, "Dance", new(18, 0), new(At: new(16, 0)));
        await RoutineAsync(f, "Old", new(17, 0), null);
        await AtAsync(f, "2026-12-18T15:59");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-18T16:00");
        // Replay the same scan in a fresh scope. Only the confirmed deliveries can prevent a repeat.
        await using (var db = f.Open())
        {
            var scan = await db.Set<TelegramReminderScanRecord>().SingleAsync();
            scan.ScannedUntilUtc = scan.ScannedUntilUtc.AddMinutes(-1);
            await db.SaveChangesAsync();
        }
        Assert.All(await RowsAsync(f), row => Assert.Equal("Confirmed", row.State));
        await AtAsync(f, "2026-12-18T16:01");
        await AtAsync(f, "2026-12-19T16:00");
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Contains(f.Messages.Sent, x => x.Text.Contains("17:00, Climbing\nManager"));
        Assert.Contains(f.Messages.Sent, x => x.Text.Contains("18:00, Dance"));
    }

    [TelegramPostgreSqlFact]
    public async Task Untimed_routines_in_quiet_hours_notify_the_evening_before()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Reading", null, new(At: new(7, 0)));
        await AtAsync(f, "2026-12-17T21:54");
        Assert.Empty(f.Messages.Sent);
        await AtAsync(f, "2026-12-17T21:55");
        Assert.Equal("Recordatorio: mañana, Reading\nManager", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_retry_respects_skips_pauses_and_changed_start_times()
    {
        await using var f = await StartAsync();
        await RoutineAsync(f, "Skipped", new(17, 0), new(60));
        await RoutineAsync(f, "Paused", new(17, 0), new(60));
        await RoutineAsync(f, "Moved", new(17, 0), new(60));
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true);
        await AtAsync(f, "2026-12-18T16:00");
        Assert.Equal(3, f.Messages.Sent.Count);
        await using (var db = f.OpenTasks())
        {
            foreach (var item in await db.Routines.Include("_targetMembers").ToListAsync())
            {
                if (item.Name.Value == "Skipped") item.SetSkipped(Friday, Friday, true);
                if (item.Name.Value == "Paused") item.Pause(Friday);
                if (item.Name.Value == "Moved") item.Update(item.Name, item.Scope, item.Color,
                    RoutineSchedule.Daily(new(18, 0)).WithReminder(new(60)), null, item.TargetMemberIds, Friday);
            }
            await db.SaveChangesAsync();
        }
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);
        await AtAsync(f, "2026-12-18T16:02");
        Assert.Equal(3, f.Messages.Sent.Count);
        await AtAsync(f, "2026-12-18T17:00");
        Assert.Equal(4, f.Messages.Sent.Count);
        Assert.Contains("18:00, Moved", f.Messages.Sent.Last().Text);
    }

    private static async Task RoutineAsync(TelegramDatabaseFixture f, string name, TimeOnly? start, RoutineReminder? reminder, DateOnly? day = null, bool daily = false)
    {
        await using var db = f.OpenTasks();
        var date = day ?? Friday;
        var schedule = (daily ? RoutineSchedule.Daily(start) : RoutineSchedule.Weekly([date.DayOfWeek], start).WithEndDate(date))
            .WithReminder(reminder);
        db.Routines.Add(Routine.Create(RoutineId.New(), FamilyId.From(f.FamilyId), RoutineName.Create(name),
            RoutineScope.Members, HexColor.From("#AABBCC"), schedule, null, [MemberId.From(f.ManagerPersonId)],
            f.Clock.Now.UtcDateTime, date.AddDays(-2)));
        await db.SaveChangesAsync();
    }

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

    /// <summary>Advances the clock using a fixed UTC+1 offset and lets the bot look at the reminders.</summary>
    private static async Task AtAsync(TelegramDatabaseFixture f, string madrid)
    {
        await TickAsync(f, madrid);
        await RunAsync(f);
    }

    private static Task TickAsync(TelegramDatabaseFixture f, string madrid) =>
        TickAsync(f, DateTimeOffset.Parse(madrid + ":00+01:00", System.Globalization.CultureInfo.InvariantCulture));

    private static async Task TickAsync(TelegramDatabaseFixture f, DateTimeOffset instant)
    {
        f.Clock.Now = instant;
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
