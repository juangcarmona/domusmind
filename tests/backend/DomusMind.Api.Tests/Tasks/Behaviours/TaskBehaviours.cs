using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Tasks;
using FluentAssertions;
using static DomusMind.Api.Tests.Tasks.Behaviours.TasksHousehold;

namespace DomusMind.Api.Tests.Tasks.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class TaskBehaviours(ComposedApp app)
{
    private static readonly DateOnly Wednesday = Household.Day;
    private static readonly DateOnly Friday = Wednesday.AddDays(2);

    [Fact]
    public async Task A_title_is_enough_to_create_a_task()
    {
        var tasks = await CreateAsync(app);

        var id = await tasks.CreateTaskAsync("Buy a bulb");

        var task = await tasks.TaskAsync(id);
        task.Title.Should().Be("Buy a bulb");
        task.Status.Should().Be("Pending");
        task.AssigneeId.Should().BeNull();
        task.EffectiveDate.Should().BeNull();
    }

    [Fact]
    public async Task A_task_without_a_title_is_not_created()
    {
        var tasks = await CreateAsync(app);

        await IsRefusedAsync(tasks.SendTaskAsync("  "), HttpStatusCode.BadRequest);
        await IsRefusedAsync(tasks.SendTaskAsync(new string('a', 201)), HttpStatusCode.BadRequest);

        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_task_is_created_with_its_assignee_and_due_date()
    {
        var tasks = await CreateAsync(app);

        var id = await tasks.CreateTaskAsync(due: Friday, assignee: tasks.Home.Adult.MemberId);

        var task = await tasks.TaskAsync(id);
        task.Status.Should().Be("Pending");
        task.AssigneeId.Should().Be(tasks.Home.Adult.MemberId);
        task.EffectiveDate.Should().Be("2027-03-12");
    }

    [Fact]
    public async Task A_task_for_someone_outside_the_household_is_not_created()
    {
        var tasks = await CreateAsync(app);
        var outsider = (await CreateAsync(app)).Home.Adult.MemberId;

        await IsRefusedAsync(tasks.SendTaskAsync(assignee: outsider), HttpStatusCode.BadRequest);

        (await tasks.TasksAsync()).Should().BeEmpty();
    }

    [Fact]
    public async Task A_change_that_is_not_valid_leaves_the_task_as_it_was()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);
        var before = await tasks.TaskAsync(id);

        await IsRefusedAsync(tasks.RescheduleAsync(id, Friday, color: "red"), HttpStatusCode.BadRequest);
        await IsRefusedAsync(tasks.RescheduleAsync(id, Friday, title: new string('a', 201)), HttpStatusCode.BadRequest);

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before);
    }

    [Fact]
    public async Task A_task_is_assigned_to_a_person_of_the_household_and_can_change_hands()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync();

        await SucceedsAsync(tasks.AssignAsync(id, tasks.Home.Adult.MemberId));
        (await tasks.TaskAsync(id)).AssigneeId.Should().Be(tasks.Home.Adult.MemberId);

        await SucceedsAsync(tasks.ReassignAsync(id, tasks.Home.Child.MemberId));
        (await tasks.TaskAsync(id)).AssigneeId.Should().Be(tasks.Home.Child.MemberId);
    }

    [Fact]
    public async Task A_task_is_not_assigned_to_someone_outside_the_household()
    {
        var tasks = await CreateAsync(app);
        var outsider = (await CreateAsync(app)).Home.Adult.MemberId;
        var id = await tasks.CreateTaskAsync();
        await SucceedsAsync(tasks.AssignAsync(id, tasks.Home.Adult.MemberId));

        foreach (var person in new[] { outsider, Guid.NewGuid() })
        {
            await IsRefusedAsync(tasks.AssignAsync(id, person), HttpStatusCode.BadRequest);
            await IsRefusedAsync(tasks.ReassignAsync(id, person), HttpStatusCode.BadRequest);
        }

        (await tasks.TaskAsync(id)).AssigneeId.Should().Be(tasks.Home.Adult.MemberId);
    }

    [Fact]
    public async Task A_pending_task_moves_to_another_day_and_keeps_the_rest()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);
        await SucceedsAsync(tasks.AssignAsync(id, tasks.Home.Adult.MemberId));
        var before = await tasks.TaskAsync(id);

        await SucceedsAsync(tasks.RescheduleAsync(id, Friday));

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before with { EffectiveDate = "2027-03-12" });
        (await tasks.AgendaDaysAsync(id, Wednesday)).Should().Equal(Friday);
    }

    [Fact]
    public async Task Completing_a_task_closes_it()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync();

        await SucceedsAsync(tasks.CompleteAsync(id));

        (await tasks.TaskAsync(id)).Status.Should().Be("Completed");
    }

    [Fact]
    public async Task A_cancelled_task_stays_in_history_and_is_not_active_work()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);

        await SucceedsAsync(tasks.CancelAsync(id));

        (await tasks.TaskAsync(id)).Status.Should().Be("Cancelled");
        (await tasks.AgendaDaysAsync(id, Wednesday)).Should().BeEmpty();
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_closed_task_does_not_change(bool completed)
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);
        await SucceedsAsync(tasks.AssignAsync(id, tasks.Home.Adult.MemberId));
        await SucceedsAsync(completed ? tasks.CompleteAsync(id) : tasks.CancelAsync(id));
        var closed = await tasks.TaskAsync(id);

        await IsRefusedAsync(tasks.CompleteAsync(id), HttpStatusCode.Conflict);
        await IsRefusedAsync(tasks.CancelAsync(id), HttpStatusCode.Conflict);
        await IsRefusedAsync(tasks.RescheduleAsync(id, Friday), HttpStatusCode.Conflict);
        await IsRefusedAsync(tasks.AssignAsync(id, tasks.Home.Child.MemberId), HttpStatusCode.Conflict);

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(closed);
    }

    [Fact]
    public async Task A_task_appears_in_the_Agenda_on_its_due_date()
    {
        var tasks = await CreateAsync(app);
        var shared = await tasks.CreateTaskAsync("Water the plants", Wednesday);
        var assigned = await tasks.CreateTaskAsync("Book the dentist", Wednesday);
        await SucceedsAsync(tasks.AssignAsync(assigned, tasks.Home.Adult.MemberId));

        foreach (var id in new[] { shared, assigned })
            (await tasks.AgendaDaysAsync(id, Wednesday.AddDays(-2))).Should().Equal(Wednesday);
    }

    [Fact]
    public async Task A_completed_task_stays_on_its_day_in_the_Agenda()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);

        await SucceedsAsync(tasks.CompleteAsync(id));

        (await tasks.AgendaDaysAsync(id, Wednesday)).Should().Equal(Wednesday);
    }

    [Fact]
    public async Task A_renamed_task_keeps_the_rest()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync("Pay the eletricity bill", Wednesday, tasks.Home.Adult.MemberId);
        var before = await tasks.TaskAsync(id);

        await SucceedsAsync(tasks.RescheduleAsync(id, Wednesday, title: "Pay the electricity bill"));

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before with { Title = "Pay the electricity bill" });
    }

    [Theory]
    [InlineData(true)]
    [InlineData(false)]
    public async Task A_closed_task_is_not_renamed(bool completed)
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday);
        await SucceedsAsync(completed ? tasks.CompleteAsync(id) : tasks.CancelAsync(id));
        var closed = await tasks.TaskAsync(id);

        await IsRefusedAsync(tasks.RescheduleAsync(id, Wednesday, title: "Another title"), HttpStatusCode.Conflict);

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(closed);
    }

    [Fact]
    public async Task A_task_without_its_assignee_keeps_the_rest()
    {
        var tasks = await CreateAsync(app);
        var id = await tasks.CreateTaskAsync(due: Wednesday, assignee: tasks.Home.Adult.MemberId);
        var before = await tasks.TaskAsync(id);

        await SucceedsAsync(tasks.UnassignAsync(id));

        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before with { AssigneeId = null, IsUnassigned = true });
    }

    [Fact]
    public async Task Archiving_an_Area_takes_it_from_its_tasks_and_routines()
    {
        var tasks = await CreateAsync(app);
        var area = await tasks.CreateAreaAsync("Pets");
        var task = (await ReadAsync<CreateTaskResponse>(tasks.Client.PostAsJsonAsync("/api/tasks",
            new CreateTaskRequest("Buy cat food", tasks.Home.Id, null, null, null, null, area)))).TaskId;
        await SucceedsAsync(tasks.SendRoutineAsync(Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { AreaId = area }));
        var (taskBefore, routineBefore) = (await tasks.TaskAsync(task), (await tasks.RoutinesAsync()).Single());
        (taskBefore.AreaId, routineBefore.AreaId).Should().Be((area, area));

        await SucceedsAsync(tasks.Client.PostAsync($"/api/responsibility-domains/{area}/archive", null));

        (await tasks.TaskAsync(task)).Should().BeEquivalentTo(taskBefore with { AreaId = null });
        (await tasks.RoutinesAsync()).Single().Should().BeEquivalentTo(routineBefore with { AreaId = null });
    }

    [Fact]
    public async Task The_description_and_the_Area_of_a_pending_task_change_and_the_rest_stays()
    {
        var tasks = await CreateAsync(app);
        var (kitchen, garden) = (await tasks.CreateAreaAsync("Kitchen"), await tasks.CreateAreaAsync("Garden"));
        var id = await tasks.CreateTaskAsync(due: Wednesday, assignee: tasks.Home.Adult.MemberId);
        var before = await tasks.TaskAsync(id);

        await SucceedsAsync(tasks.RescheduleAsync(id, Wednesday, details: new("Ask for the invoice", kitchen)));
        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before with { Description = "Ask for the invoice", AreaId = kitchen });

        await SucceedsAsync(tasks.RescheduleAsync(id, Friday));
        (await tasks.TaskAsync(id)).Should().Match<EnrichedTimelineEntry>(task => task.Description == "Ask for the invoice" && task.AreaId == kitchen);

        await SucceedsAsync(tasks.RescheduleAsync(id, Wednesday, details: new(null, garden)));
        (await tasks.TaskAsync(id)).Should().BeEquivalentTo(before with { AreaId = garden });

        await SucceedsAsync(tasks.CompleteAsync(id));
        await IsRefusedAsync(tasks.RescheduleAsync(id, Wednesday, details: new("Too late", null)), HttpStatusCode.Conflict);
        (await tasks.TaskAsync(id)).AreaId.Should().Be(garden);
    }

    [Fact]
    public async Task Work_does_not_take_an_Area_of_another_household_or_an_archived_one()
    {
        var tasks = await CreateAsync(app);
        var foreign = await (await CreateAsync(app)).CreateAreaAsync("Kitchen");
        var archived = await tasks.CreateAreaAsync("Garden");
        await SucceedsAsync(tasks.Client.PostAsync($"/api/responsibility-domains/{archived}/archive", null));
        var id = await tasks.CreateTaskAsync(due: Wednesday);

        foreach (var area in new[] { foreign, archived })
        {
            await IsRefusedAsync(tasks.RescheduleAsync(id, Wednesday, details: new(null, area)), HttpStatusCode.BadRequest);
            await IsRefusedAsync(tasks.Client.PostAsJsonAsync("/api/tasks",
                new CreateTaskRequest("Buy seeds", tasks.Home.Id, null, null, null, null, area)), HttpStatusCode.BadRequest);
            await IsRefusedAsync(tasks.SendRoutineAsync(Weekly(tasks.Home.Id, DayOfWeek.Tuesday) with { AreaId = area }), HttpStatusCode.BadRequest);
        }

        (await tasks.TasksAsync()).Should().ContainSingle().Which.AreaId.Should().BeNull();
        (await tasks.RoutinesAsync()).Should().BeEmpty();
    }
}
