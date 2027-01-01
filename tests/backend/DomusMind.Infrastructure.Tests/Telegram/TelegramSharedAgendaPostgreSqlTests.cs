using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.Enums;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DayOfWeek = System.DayOfWeek;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramSharedAgendaPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Shared_day_includes_applicable_routines_and_all_meal_slots_in_both_delivery_paths()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = DateTimeOffset.Parse("2026-12-22T07:55:00Z");
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var job = await f.SummaryAsync();

        var now = f.Clock.Now.UtcDateTime;
        var family = FamilyId.From(f.FamilyId);
        await using var db = f.Open();
        var home = await db.Families.SingleAsync(x => x.Id == family);
        var child = home.AddMember(MemberId.New(), MemberName.Create("Ana"), MemberRole.Child, now);
        var secondChild = home.AddMember(MemberId.New(), MemberName.Create("Leo"), MemberRole.Child, now);
        var otherHome = Family.Create(FamilyId.New(), FamilyName.Create("Otro hogar sintético"), "es", now);
        var foreignMember = otherHome.AddMember(MemberId.New(), MemberName.Create("FOREIGN-MEMBER"), MemberRole.Child, now);
        db.Families.Add(otherHome);

        Routine MemberRoutine(string title, RoutineSchedule schedule, params MemberId[] targets) =>
            Routine.Create(RoutineId.New(), family, RoutineName.Create(title), RoutineScope.Members,
                HexColor.From("#AABBCC"), schedule, targets, now);
        var paused = MemberRoutine("PAUSED-ROUTINE", RoutineSchedule.Daily(), child.Id);
        paused.Pause(DateOnly.FromDateTime(now));
        var day = DateOnly.FromDateTime(now);
        var skipped = MemberRoutine("SKIPPED-ROUTINE", RoutineSchedule.Daily(), child.Id);
        skipped.SetSkipped(day, day, true);
        var ended = MemberRoutine("ENDED-ROUTINE", RoutineSchedule.Daily().WithEndDate(day.AddDays(-1)), child.Id);
        var dance = MemberRoutine("Dance", RoutineSchedule.Daily(new(16, 0)), child.Id);
        dance.Move(day.AddDays(1), day, day, new(18, 0));
        var routines = new[]
        {
            MemberRoutine("Uniforme de prueba", RoutineSchedule.Weekly([DayOfWeek.Tuesday], new TimeOnly(7, 30)),
                secondChild.Id, child.Id, foreignMember.Id, MemberId.New()),
            MemberRoutine("Merienda de prueba", RoutineSchedule.Monthly([22], new TimeOnly(17, 0), new TimeOnly(17, 30)), child.Id),
            MemberRoutine("WEDNESDAY-ROUTINE", RoutineSchedule.Weekly([DayOfWeek.Wednesday]), child.Id),
            MemberRoutine("STALE-TARGETS-ROUTINE", RoutineSchedule.Daily(), foreignMember.Id, MemberId.New()),
            paused, skipped, ended, dance,
            Routine.Create(RoutineId.New(), family, RoutineName.Create("Reciclaje del hogar"),
                RoutineScope.Household, HexColor.From("#AABBCC"), RoutineSchedule.Daily().WithEndDate(day), [], now),
            Routine.Create(RoutineId.New(), otherHome.Id, RoutineName.Create("FOREIGN-ROUTINE"),
                RoutineScope.Household, HexColor.From("#AABBCC"), RoutineSchedule.Daily(), [], now),
        };

        var meals = MealPlan.Create(MealPlanId.New(), family, new DateOnly(2026, 12, 21),
            affectsWholeHousehold: false, now);
        var slots = new (MealType Type, string Label, string Title)[]
        {
            (MealType.Breakfast, "Desayuno", "Tostadas"),
            (MealType.MidMorningSnack, "Media mañana", "Manzana"),
            (MealType.Lunch, "Almuerzo", "Sopa"),
            (MealType.AfternoonSnack, "Merienda", "Bocadillo"),
            (MealType.Dinner, "Cena", "Tortilla"),
        };
        foreach (var (type, _, title) in slots)
            meals.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Tuesday,
                type, MealSourceType.FreeText, null, title, null, false, false, f.Clock.Now.UtcDateTime);
        meals.UpdateSlot(DomusMind.Domain.MealPlanning.Enums.DayOfWeek.Wednesday,
            MealType.AfternoonSnack, MealSourceType.FreeText, null, "NEXT-DAY-MEAL",
            null, false, false, now);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await using (var tasksDb = f.OpenTasks())
        {
            tasksDb.Set<Routine>().AddRange(routines);
            await tasksDb.SaveChangesAsync();
        }
        await using var mealDb = f.OpenMeals();
        mealDb.Set<MealPlan>().Add(meals);
        await mealDb.SaveChangesAsync();

        var direct = await h.Mention("/today@fixture_bot");
        Assert.True(await h.Produce(direct));
        await h.Deliver(direct);

        await Tick(f, "2026-12-22T08:00:00Z");
        var scheduled = Assert.IsType<Guid>(await Schedule(f, job.Id));
        Assert.True(await h.Produce(scheduled));
        await h.Deliver(scheduled);

        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.All(f.Messages.Sent, message =>
        {
            Assert.All(slots, slot => Assert.Contains($"• {slot.Label} · {slot.Title} (Plan de comidas)", message.Text));
            Assert.Contains("16:00 · Dance (Rutina) · Ana", message.Text);
            Assert.Contains("18:00 · Dance (Rutina) · Ana", message.Text);
            var uniformLine = Assert.Single(message.Text.Split('\n'), line => line.Contains("Uniforme de prueba"));
            Assert.Contains("07:30 · Uniforme de prueba (Rutina) · Ana, Leo", uniformLine);
            Assert.Contains("17:00–17:30 · Merienda de prueba (Rutina) · Ana", message.Text);
            Assert.Contains("Reciclaje del hogar (Rutina)", message.Text);
            foreach (var excluded in new[] { "WEDNESDAY-ROUTINE", "STALE-TARGETS-ROUTINE", "PAUSED-ROUTINE", "SKIPPED-ROUTINE", "ENDED-ROUTINE",
                         "FOREIGN-ROUTINE", "FOREIGN-MEMBER", "NEXT-DAY-MEAL", "OWNER-ONLY-EXTERNAL-SENTINEL" })
                Assert.DoesNotContain(excluded, message.Text);
        });
    }

    [TelegramPostgreSqlFact]
    public async Task The_next_summary_uses_the_civil_day_and_waits_for_the_end_of_quiet_hours()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        f.Clock.Now = new DateTimeOffset(2026, 12, 22, 8, 15, 0, TimeSpan.Zero);
        await TelegramAnswerHarness.CreateAsync(f);

        await f.SummaryAsync(at: "07:30");
        Assert.Equal(new DateTime(2026, 12, 23, 7, 0, 0, DateTimeKind.Utc), await NextAsync(f));
        await f.SummaryAsync(at: "09:30");
        Assert.Equal(new DateTime(2026, 12, 22, 8, 30, 0, DateTimeKind.Utc), await NextAsync(f));
        await f.SummaryAsync(at: "08:30");
        Assert.Equal(new DateTime(2026, 12, 23, 7, 30, 0, DateTimeKind.Utc), await NextAsync(f));
    }

    [TelegramPostgreSqlFact]
    public async Task ConcurrentSaveHasOneScheduleAndAnEditDoesNotReplayAnOccurrence()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var request = await f.SummaryRequestAsync();
        async Task<TelegramMutationResult?> Save()
        {
            try { return await f.Send(request); }
            catch (TelegramOperationException error) when (error.Code is "concurrent_or_conflicting_change" or "configuration_changed") { return null; }
        }

        var attempts = await Task.WhenAll(Save(), Save());
        var first = attempts.First(result => result is not null)!;
        Assert.All(attempts.OfType<TelegramMutationResult>(), result => Assert.Equal(first.Id, result.Id));
        Assert.Equal(first.Id, (await f.Send(request)).Id);
        await using var db = f.Open();
        Assert.Equal(first.Id, (await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleAsync()).Id);

        await Tick(f, "2026-12-14T08:00:00Z");
        var execution = (await Schedule(f, first.Id))!.Value;
        Assert.True(await h.Produce(execution));
        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(execution);
        await h.Deliver(execution);
        Assert.Single(f.Messages.Sent);
        var settings = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("Uncertain", settings.LastState);

        var saved = await f.SummaryAsync(at: "10:00");
        Assert.Equal(first.Id, saved.Id);
        await Tick(f, "2026-12-14T09:00:00Z");
        Assert.Null(await Schedule(f, first.Id));
        Assert.Equal(new DateOnly(2026, 12, 14), (await db.Set<TelegramPublicationJobRecord>()
            .AsNoTracking().SingleAsync()).LocalDateFence);
        Assert.Single(await db.Set<TelegramExecutionRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task AWithdrawalStopsABuiltAnswerAndAudienceDriftRefusesTheFirstSave()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await h.Mention("/today@fixture_bot");
        Assert.True(await h.Produce(id));
        await f.WithdrawReadingAsync();
        await h.Deliver(id);
        Assert.Empty(f.Messages.Sent);

        await f.AllowReadingAsync();
        f.Bot.Count = 3;
        var retry = await f.SummaryRequestAsync();
        Assert.Equal("audience_unverified",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(retry))).Code);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramPublicationJobRecord>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task TheDecisionRemainsCurrentAfterFortyDaysWithoutInference()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var day = f.Clock.Now.AddDays(40);
        await Tick(f, day.ToString("O"));

        var id = await h.Mention("/today@fixture_bot");
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        Assert.Single(f.Messages.Sent);
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
    }

    private static async Task<DateTime?> NextAsync(TelegramDatabaseFixture f) =>
        (await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).NextAtUtc;

    private static async Task Tick(TelegramDatabaseFixture f, string at)
    {
        f.Clock.Now = DateTimeOffset.Parse(at);
        await using var db = f.Open();
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
    }

    private static async Task<Guid?> Schedule(TelegramDatabaseFixture f, Guid id)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(id, default);
    }
}
