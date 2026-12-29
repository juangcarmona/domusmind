using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Tasks;
using FluentAssertions;
using WeeklyGridRoutineItem = DomusMind.Contracts.Family.WeeklyGridRoutineItem;
using static DomusMind.Api.Tests.Tasks.Behaviours.TasksHousehold;

namespace DomusMind.Api.Tests.Tasks.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class RoutineBehaviours(ComposedApp app)
{
    private static readonly DateOnly Monday = Household.Day.AddDays(-2);
    private static readonly DateOnly Tuesday = Monday.AddDays(1);
    private static readonly DateOnly Friday = Monday.AddDays(4);

    [Fact]
    public async Task A_weekly_routine_starts_active_and_appears_on_its_days_without_creating_tasks()
    {
        var tasks = await CreateAsync(app);

        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday, DayOfWeek.Friday);

        (await tasks.RoutinesAsync()).Should().ContainSingle().Which.Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Tuesday, Friday);
        (await tasks.AgendaDaysAsync(id, Monday.AddDays(7))).Should().Equal(Tuesday.AddDays(7), Friday.AddDays(7));
        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_without_a_valid_recurrence_is_not_created()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id);

        CreateRoutineRequest[] invalid =
        [
            routine,
            routine with { Frequency = "Monthly" },
            routine with { Frequency = "Monthly", DaysOfMonth = [32] },
            routine with { Frequency = "Yearly", DaysOfMonth = [1] },
            routine with { Frequency = "Yearly", MonthOfYear = 5 },
            routine with { Frequency = "Yearly", MonthOfYear = 4, DaysOfMonth = [31] },
        ];
        foreach (var request in invalid) await IsRefusedAsync(tasks.SendRoutineAsync(request), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_for_specific_people_names_them()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { Scope = "Members" };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_does_not_name_people_outside_the_household()
    {
        var tasks = await CreateAsync(app);
        var outsider = (await CreateAsync(app)).Home.Adult.MemberId;
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { Scope = "Members", TargetMemberIds = [outsider] };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task An_updated_routine_appears_as_its_new_definition_says()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Recycle the glass", "Members", "#FFAA00",
            "Weekly", [DayOfWeek.Friday], [], null, null, null, [tasks.Home.Child.MemberId], null)));

        var routine = (await tasks.RoutinesAsync()).Should().ContainSingle().Subject;
        routine.RoutineId.Should().Be(id);
        routine.Name.Should().Be("Recycle the glass");
        routine.Scope.Should().Be("Members");
        routine.Color.Should().Be("#FFAA00");
        routine.TargetMemberIds.Should().Equal(tasks.Home.Child.MemberId);
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Friday);
    }

    [Fact]
    public async Task A_paused_routine_leaves_the_Agenda_until_someone_resumes_it()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);

        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Paused");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().BeEmpty();
        await IsRefusedAsync(tasks.PauseAsync(id), HttpStatusCode.Conflict);

        await SucceedsAsync(tasks.ResumeAsync(id));
        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Monday)).Should().Equal(Tuesday);
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.Conflict);
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_deleted_routine_no_longer_exists_nor_appears_in_the_Agenda(bool paused)
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateRoutineAsync(DayOfWeek.Tuesday);
        if (paused) await SucceedsAsync(tasks.PauseAsync(id));

        await SucceedsAsync(tasks.DeleteRoutineAsync(id));

        (await tasks.RoutinesAsync()).Should().BeEmpty();
        (await tasks.AgendaDaysAsync(id, Monday)).Should().BeEmpty();
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task A_routine_does_not_appear_before_the_day_it_was_created()
    {
        var tasks = await CreateAsync(app);

        var id = await DailyAsync(tasks);

        (await tasks.AgendaDaysAsync(id, Today.AddDays(-6))).Should().Equal(Today);
        (await tasks.AgendaDaysAsync(id, new DateOnly(2020, 1, 6))).Should().BeEmpty();
    }

    [Fact]
    public async Task A_change_of_a_routine_counts_from_its_day()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 3);

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Feed the cats", "Household", "#FFAA00",
            "Weekly", [Today.DayOfWeek], [], null, null, null, [], null)));

        (await tasks.AgendaDaysAsync(id, Today.AddDays(-3))).Should().Equal(Today.AddDays(-3), Today.AddDays(-2), Today.AddDays(-1), Today);
        NameAndColour(await tasks.RoutineEntryAsync(id, Today.AddDays(-1))).Should().Be(("Take the bins out", "#A9BCF5"));
        NameAndColour(await tasks.RoutineEntryAsync(id, Today)).Should().Be(("Feed the cats", "#FFAA00"));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(1))).Should().Equal(Today.AddDays(7));
    }

    [Fact]
    public async Task A_resumed_routine_keeps_the_days_before_the_pause_and_does_not_add_those_of_the_pause()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 2);
        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-3))).Should().Equal(Today.AddDays(-2), Today.AddDays(-1));
        await tasks.DaysPassAsync(id, 3);

        await SucceedsAsync(tasks.ResumeAsync(id));

        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-6))).Should().Equal(Today.AddDays(-5), Today.AddDays(-4), Today);
        (await tasks.AgendaDaysAsync(id, Today)).Should().HaveCount(7);
    }

    [Fact]
    public async Task A_routine_of_the_31st_skips_a_shorter_month_and_one_of_the_last_day_does_not()
    {
        var tasks = await CreateAsync(app);
        var monthly = Weekly(tasks.Home.Id) with { Frequency = "Monthly" };
        var only31 = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(monthly with { DaysOfMonth = [31] }))).RoutineId;
        var last = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(monthly with { LastDayOfMonth = true }))).RoutineId;

        foreach (var (month, day31) in new[] { (3, true), (4, false), (5, true) })
        {
            var end = new DateOnly(2027, month, 1).AddMonths(1).AddDays(-1);
            (await tasks.AgendaDaysAsync(last, end.AddDays(-6))).Should().Equal(end);
            (await tasks.AgendaDaysAsync(only31, end.AddDays(-6))).Should().Equal(day31 ? [end] : []);
        }
        (await tasks.AgendaDaysAsync(last, new DateOnly(2028, 2, 23))).Should().Equal(new DateOnly(2028, 2, 29));
    }

    [Fact]
    public async Task A_routine_shows_its_time_span_and_its_Area()
    {
        var tasks = await CreateAsync(app);
        var area = await tasks.CreateAreaAsync("Pets");

        var id = (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(Weekly(tasks.Home.Id, DayOfWeek.Tuesday)
            with { Time = new TimeOnly(18, 0), EndTime = new TimeOnly(19, 0), AreaId = area }))).RoutineId;

        var routine = (await tasks.RoutinesAsync()).Single();
        (routine.Time, routine.EndTime, routine.AreaId).Should().Be((new TimeOnly(18, 0), new TimeOnly(19, 0), area));
        var shown = await tasks.RoutineEntryAsync(id, Tuesday);
        (shown.Time, shown.EndTime).Should().Be(("18:00", "19:00"));
    }

    [Fact]
    public async Task A_routine_that_ends_without_a_start_or_before_it_is_not_created()
    {
        var tasks = await CreateAsync(app);
        var routine = Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { EndTime = new TimeOnly(17, 0) };

        await IsRefusedAsync(tasks.SendRoutineAsync(routine), HttpStatusCode.BadRequest);
        await IsRefusedAsync(tasks.SendRoutineAsync(routine with { Time = new TimeOnly(18, 0) }), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_routine_paused_until_a_date_is_active_again_on_that_date()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await tasks.DaysPassAsync(id, 1);

        await SucceedsAsync(tasks.PauseAsync(id, Today.AddDays(3)));

        var paused = (await tasks.RoutinesAsync()).Single();
        (paused.Status, paused.PausedUntil).Should().Be(("Paused", Today.AddDays(3)));
        DateOnly[] expected = [Today.AddDays(-1), Today.AddDays(3), Today.AddDays(4), Today.AddDays(5)];
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-1))).Should().Equal(expected);

        await tasks.DaysPassAsync(id, 3);
        var active = (await tasks.RoutinesAsync()).Single();
        (active.Status, active.PausedUntil).Should().Be(("Active", null));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-4))).Should().Equal(expected.Select(day => day.AddDays(-3)));
        await IsRefusedAsync(tasks.ResumeAsync(id), HttpStatusCode.Conflict);

        await SucceedsAsync(tasks.PauseAsync(id));
        (await tasks.AgendaDaysAsync(id, Today.AddDays(-4))).Should().Equal(Today.AddDays(-4));
    }

    [Fact]
    public async Task A_person_can_end_a_dated_pause_before_its_date()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);
        await SucceedsAsync(tasks.PauseAsync(id, Today.AddDays(5)));

        await SucceedsAsync(tasks.ResumeAsync(id));

        (await tasks.RoutinesAsync()).Single().PausedUntil.Should().BeNull();
        (await tasks.AgendaDaysAsync(id, Today)).Should().HaveCount(7);
    }

    [Fact]
    public async Task A_pause_does_not_last_until_a_day_that_has_come()
    {
        var tasks = await CreateAsync(app);
        var id = await DailyAsync(tasks);

        await IsRefusedAsync(tasks.PauseAsync(id, Today), HttpStatusCode.BadRequest);

        (await tasks.RoutinesAsync()).Single().Status.Should().Be("Active");
    }

    private static DateOnly Today => DateOnly.FromDateTime(DateTime.UtcNow);

    private static (string, string) NameAndColour(WeeklyGridRoutineItem shown) => (shown.Name, shown.Color);

    private static async Task<Guid> DailyAsync(TasksHousehold tasks) =>
        (await ReadAsync<CreateRoutineResponse>(tasks.SendRoutineAsync(Weekly(tasks.Home.Id) with { Frequency = "Daily" }))).RoutineId;
}
