using System.Net;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Tasks;
using FluentAssertions;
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

        await SucceedsAsync(tasks.UpdateRoutineAsync(id, new UpdateRoutineRequest("Recycle the glass", "Members", "Scheduled", "#FFAA00",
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
}
