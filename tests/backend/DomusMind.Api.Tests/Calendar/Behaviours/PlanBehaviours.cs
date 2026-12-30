using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>
/// The Plans of a household through the API of the composed application, on PostgreSQL. Each test checks a Structured Behaviour,
/// from its Given to every outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class PlanBehaviours(ComposedApp app)
{
    private const string Day = "2027-03-12";

    [Fact]
    public async Task A_title_and_a_start_are_enough_for_a_Plan_of_the_household()
    {
        var home = await Household.CreateAsync(app);

        var id = await ScheduleAsync(home, Plan(home, "  Dentist "));

        var plan = await PlanAsync(home, id);
        (plan.Title, plan.Date, plan.Time, plan.EndDate, plan.Status).Should().Be(("Dentist", Day, "17:00", null, "Scheduled"));
        plan.ParticipantMemberIds.Should().BeEmpty();
        (await PlansAsync(await Household.CreateAsync(app))).Should().BeEmpty();
        await IsRefusedAsync((await Household.CreateAsync(app)).Manager.Client.GetAsync($"/api/events?familyId={home.Id}"), HttpStatusCode.Forbidden);
    }

    [Theory]
    [InlineData(null)]
    [InlineData(Day)]
    [InlineData("2027-03-14")]
    public async Task A_Plan_can_last_one_day_or_several_without_a_time(string? end)
    {
        var home = await Household.CreateAsync(app);

        var id = await ScheduleAsync(home, Plan(home, "School trip") with { Time = null, EndDate = end });

        var plan = await PlanAsync(home, id);
        (plan.Date, plan.Time, plan.Status).Should().Be((Day, null, "Scheduled"));
        (plan.EndDate ?? Day).Should().Be(end ?? Day);
    }

    [Fact]
    public async Task A_Plan_that_ends_before_it_starts_or_has_no_valid_title_is_not_created()
    {
        var home = await Household.CreateAsync(app);
        var plan = Plan(home, "Dentist");

        foreach (var wrong in new[]
        {
            plan with { EndDate = Day, EndTime = "16:00" }, plan with { EndDate = Day, EndTime = "17:00" }, plan with { Time = null, EndDate = "2027-03-11" },
            plan with { Title = " " }, plan with { Title = new string('a', 201) }, plan with { Date = "soon" },
        })
            await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync("/api/events", wrong));

        (await PlansAsync(home)).Should().BeEmpty();
    }

    [Fact]
    public async Task Only_members_of_the_household_take_part_and_each_one_once()
    {
        var home = await Household.CreateAsync(app);
        var stranger = (await Household.CreateAsync(app)).Adult.MemberId;

        foreach (var people in new Guid[][] { [stranger], [home.Adult.MemberId, Guid.NewGuid()], [home.Adult.MemberId, home.Adult.MemberId] })
            await IsRefusedAsync(home.Manager.Client.PostAsJsonAsync("/api/events", Plan(home, "Dentist", people)));
        (await PlansAsync(home)).Should().BeEmpty();

        var id = await ScheduleAsync(home, Plan(home, "Dentist", home.Adult.MemberId));
        await IsRefusedAsync(JoinAsync(home, id, stranger));
        await IsRefusedAsync(JoinAsync(home, id, home.Adult.MemberId), HttpStatusCode.Conflict);
        (await PlanAsync(home, id)).ParticipantMemberIds.Should().Equal(home.Adult.MemberId);
    }

    [Fact]
    public async Task People_join_and_leave_a_Plan_and_the_rest_of_it_stays()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, Plan(home, "Dentist", home.Adult.MemberId));
        var before = await PlanAsync(home, id);

        await SucceedsAsync(JoinAsync(home, id, home.Child.MemberId));
        (await PlanAsync(home, id)).ParticipantMemberIds.Should().BeEquivalentTo([home.Adult.MemberId, home.Child.MemberId]);

        await SucceedsAsync(LeaveAsync(home, id, home.Child.MemberId));
        (await PlanAsync(home, id)).Should().BeEquivalentTo(before);
        await IsRefusedAsync(LeaveAsync(home, id, home.Child.MemberId), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Moving_a_Plan_changes_only_its_time()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, Plan(home, "Dentist", home.Child.MemberId) with { Description = "Bring the card", Color = "#2F855A" });
        await SucceedsAsync(RemindAsync(home, id, 30));
        var before = await PlanAsync(home, id);

        await SucceedsAsync(MoveAsync(home, id, new("2027-03-19", "18:30", "2027-03-19", "19:30", null, null, null)));

        var after = await PlanAsync(home, id);
        after.Should().BeEquivalentTo(before with { Date = "2027-03-19", Time = "18:30", EndDate = "2027-03-19", EndTime = "19:30" });
        await SucceedsAsync(MoveAsync(home, id, new("2027-03-20", "09:00", null, null, null, null, null)));
        (await PlanAsync(home, id)).Should().BeEquivalentTo(before with { Date = "2027-03-20", Time = "09:00" }, "the end is optional");
        await SucceedsAsync(MoveAsync(home, id, new("2027-03-19", "18:30", "2027-03-19", "19:30", null, null, null)));
        await IsRefusedAsync(RemindAsync(home, id, 30), HttpStatusCode.Conflict);
        await IsRefusedAsync(MoveAsync(home, id, new("2027-03-20", "18:30", "2027-03-20", "18:00", null, null, null)));
        await IsRefusedAsync(MoveAsync(home, id, new("2027-03-20", null, "2027-03-19", null, null, null, null)));
        (await PlanAsync(home, id)).Should().BeEquivalentTo(after);
    }

    [Fact]
    public async Task The_details_of_a_Plan_change_and_its_time_people_and_reminders_stay()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, Plan(home, "Dentist", home.Child.MemberId) with { EndDate = Day, EndTime = "18:00" });
        await SucceedsAsync(RemindAsync(home, id, 1440));
        var before = await PlanAsync(home, id);

        await SucceedsAsync(MoveAsync(home, id, new(Day, "17:00", Day, "18:00", "Dentist - Juanito", "Bring the card", "#C53030")));

        var changed = before with { Title = "Dentist - Juanito", Color = "#C53030", Description = "Bring the card" };
        (await PlanAsync(home, id)).Should().BeEquivalentTo(changed);
        await SucceedsAsync(MoveAsync(home, id, new(Day, "17:00", Day, "18:00", "Dentist", null, null)));
        (await PlanAsync(home, id)).Should().BeEquivalentTo(changed with { Title = "Dentist" }, "the description was not part of the change");
        await SucceedsAsync(MoveAsync(home, id, new(Day, "17:00", Day, "18:00", "Dentist - Juanito", "", null)));
        (await PlanAsync(home, id)).Should().BeEquivalentTo(changed with { Description = null });
        await IsRefusedAsync(RemindAsync(home, id, 1440), HttpStatusCode.Conflict);
        await IsRefusedAsync(MoveAsync(home, id, new(Day, "17:00", Day, "18:00", new string('a', 201), null, null)));
    }

    [Fact]
    public async Task A_cancelled_Plan_stays_in_history_and_nothing_about_it_changes()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, Plan(home, "Dentist", home.Adult.MemberId));
        await SucceedsAsync(RemindAsync(home, id, 1440));

        await SucceedsAsync(CancelAsync(home, id));

        var cancelled = await PlanAsync(home, id);
        cancelled.Status.Should().Be("Cancelled");
        var week = (await home.Manager.Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{home.Id}/weekly-grid?weekStart={Day}"))!;
        week.SharedCells.Concat(week.Members.SelectMany(member => member.Cells)).SelectMany(cell => cell.Events).Should().BeEmpty("it left active planning");
        (await home.Adult.Client.GetFromJsonAsync<MemberAgendaResponse>($"/api/families/{home.Id}/members/{home.Adult.MemberId}/agenda?from={Day}&to={Day}"))!
            .Items.Should().BeEmpty();
        foreach (var change in new Func<Task<HttpResponseMessage>>[]
        {
            () => CancelAsync(home, id), () => MoveAsync(home, id, new("2027-03-19", "18:30", "2027-03-19", "19:30", null, null, null)),
            () => MoveAsync(home, id, new(Day, "17:00", Day, "18:00", "Other", "Other", "#C53030")), () => JoinAsync(home, id, home.Child.MemberId),
            () => LeaveAsync(home, id, home.Adult.MemberId), () => RemindAsync(home, id, 30), () => ForgetReminderAsync(home, id, 1440),
        })
            await IsRefusedAsync(change(), HttpStatusCode.Conflict);
        (await PlanAsync(home, id)).Should().BeEquivalentTo(cancelled);
    }

    [Fact]
    public async Task A_Plan_has_one_reminder_for_each_time_before_it()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, Plan(home, "Dentist"));

        await SucceedsAsync(RemindAsync(home, id, 30));
        await SucceedsAsync(RemindAsync(home, id, 1440));
        await IsRefusedAsync(RemindAsync(home, id, 30), HttpStatusCode.Conflict);
        await IsRefusedAsync(RemindAsync(home, id, 0));
        await IsRefusedAsync(RemindAsync(home, id, -5));

        await SucceedsAsync(ForgetReminderAsync(home, id, 30));
        await IsRefusedAsync(ForgetReminderAsync(home, id, 30), HttpStatusCode.NotFound);
        await IsRefusedAsync(RemindAsync(home, id, 1440), HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task A_child_creates_and_changes_only_the_Plans_for_themselves()
    {
        var home = await Household.CreateAsync(app);
        var (child, own) = (home.Child.Client, home.Child.MemberId);
        foreach (var people in new Guid[][] { [], [home.Adult.MemberId], [own, home.Adult.MemberId] })
            await IsRefusedAsync(child.PostAsJsonAsync("/api/events", Plan(home, "Football", people)), HttpStatusCode.Forbidden);
        (await PlansAsync(home)).Should().BeEmpty();

        using var created = await child.PostAsJsonAsync("/api/events", Plan(home, "Football", own));
        created.StatusCode.Should().Be(HttpStatusCode.Created);
        var id = (await created.Content.ReadFromJsonAsync<ScheduleEventResponse>())!.CalendarEventId;
        await SucceedsAsync(child.PostAsJsonAsync($"/api/events/{id}/reschedule", new RescheduleEventRequest(Day, "18:00", null, null, "Football match", "Bring water", null)));
        await SucceedsAsync(child.PostAsJsonAsync($"/api/events/{id}/reminders", new AddReminderRequest(30)));
        await SucceedsAsync(child.DeleteAsync($"/api/events/{id}/reminders/30"));
        await IsRefusedAsync(child.PostAsJsonAsync($"/api/events/{id}/participants", new AddEventParticipantRequest(home.Adult.MemberId)), HttpStatusCode.Forbidden);
        await IsRefusedAsync(child.DeleteAsync($"/api/events/{id}/participants/{own}"), HttpStatusCode.Forbidden);
        (await PlanAsync(home, id)).Should().BeEquivalentTo(new { Title = "Football match", Time = "18:00", ParticipantMemberIds = new[] { own }, CanChange = true });
        await SucceedsAsync(child.PostAsync($"/api/events/{id}/cancel", null));
    }

    [Fact]
    public async Task A_child_reads_the_Plans_of_others_and_cannot_change_them_not_even_the_ones_of_unknown_origin()
    {
        var home = await Household.CreateAsync(app);
        var byAdult = await ScheduleAsync(home, Plan(home, "Dentist", home.Child.MemberId));
        using var response = await home.Child.Client.PostAsJsonAsync("/api/events", Plan(home, "Football", home.Child.MemberId));
        var old = (await response.Content.ReadFromJsonAsync<ScheduleEventResponse>())!.CalendarEventId;
        using (var scope = app.Services.CreateScope())
            await scope.ServiceProvider.GetRequiredService<CalendarDbContext>().Database
                .ExecuteSqlAsync($"UPDATE calendar.calendar_events SET created_by_member_id = NULL WHERE id = {old}");

        var seen = (await home.Child.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events;

        seen.Should().HaveCount(2).And.OnlyContain(plan => !plan.CanChange);
        (await PlansAsync(home)).Should().OnlyContain(plan => plan.CanChange);
        foreach (var plan in new[] { byAdult, old })
            await IsRefusedAsync(home.Child.Client.PostAsync($"/api/events/{plan}/cancel", null), HttpStatusCode.Forbidden);
        await SucceedsAsync(home.Adult.Client.PostAsync($"/api/events/{old}/cancel", null));
    }

    private static ScheduleEventRequest Plan(Household home, string title, params Guid[] people) =>
        new(title, home.Id, Day, "17:00", null, null, null, null, people, null);

    private static async Task<Guid> ScheduleAsync(Household home, ScheduleEventRequest plan)
    {
        using var response = await home.Manager.Client.PostAsJsonAsync("/api/events", plan);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ScheduleEventResponse>())!.CalendarEventId;
    }

    private static async Task<IReadOnlyCollection<FamilyTimelineEventItem>> PlansAsync(Household home) =>
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events;

    private static async Task<FamilyTimelineEventItem> PlanAsync(Household home, Guid id) =>
        (await PlansAsync(home)).Single(plan => plan.CalendarEventId == id);

    private static Task<HttpResponseMessage> MoveAsync(Household home, Guid id, RescheduleEventRequest change) =>
        home.Manager.Client.PostAsJsonAsync($"/api/events/{id}/reschedule", change);

    private static Task<HttpResponseMessage> CancelAsync(Household home, Guid id) => home.Manager.Client.PostAsync($"/api/events/{id}/cancel", null);

    private static Task<HttpResponseMessage> JoinAsync(Household home, Guid id, Guid person) =>
        home.Manager.Client.PostAsJsonAsync($"/api/events/{id}/participants", new AddEventParticipantRequest(person));

    private static Task<HttpResponseMessage> LeaveAsync(Household home, Guid id, Guid person) =>
        home.Manager.Client.DeleteAsync($"/api/events/{id}/participants/{person}");

    private static Task<HttpResponseMessage> RemindAsync(Household home, Guid id, int minutes) =>
        home.Manager.Client.PostAsJsonAsync($"/api/events/{id}/reminders", new AddReminderRequest(minutes));

    private static Task<HttpResponseMessage> ForgetReminderAsync(Household home, Guid id, int minutes) =>
        home.Manager.Client.DeleteAsync($"/api/events/{id}/reminders/{minutes}");

    private static async Task SucceedsAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task IsRefusedAsync(Task<HttpResponseMessage> request, HttpStatusCode reason = HttpStatusCode.BadRequest)
    {
        using var response = await request;
        response.StatusCode.Should().Be(reason, await response.Content.ReadAsStringAsync());
    }
}
