using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;
using FluentAssertions;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>Setting the reminders of a Plan and the quiet hours of the household, through the API of the composed application.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class ReminderBehaviours(ComposedApp app)
{
    private const string Friday = "2027-03-12";

    [Theory]
    [InlineData("17:00", 120, "2027-03-12T15:00", false, "2027-03-12T15:00")]
    [InlineData("10:00", 180, "2027-03-12T07:00", true, "2027-03-12T08:00")]
    [InlineData("09:00", 60, "2027-03-12T08:00", false, "2027-03-12T08:00")]
    [InlineData("09:00", 90, "2027-03-12T07:30", true, "2027-03-12T08:00")]
    [InlineData("08:30", 90, "2027-03-12T07:00", true, "2027-03-11T21:59")]
    [InlineData("07:30", 60, "2027-03-12T06:30", true, "2027-03-11T21:59")]
    [InlineData("23:30", 60, "2027-03-12T22:30", true, "2027-03-12T21:59")]
    [InlineData("23:00", 1440, "2027-03-11T23:00", true, "2027-03-12T08:00")]
    [InlineData(null, 1440, "2027-03-11T00:00", true, "2027-03-11T08:00")]
    public async Task A_reminder_in_quiet_hours_waits_until_they_end_or_goes_before_them_if_that_is_too_late(
        string? time, int minutes, string falls, bool quiet, string sent)
    {
        var home = await Household.CreateAsync(app);

        var answer = await TimesAsync(home, time, minutes);

        (answer.QuietHoursStart, answer.QuietHoursEnd).Should().Be(("22:00", "08:00"));
        answer.Reminders.Should().Equal(new ReminderTime(minutes, falls, quiet, sent));
    }

    [Fact]
    public async Task A_manager_changes_the_quiet_hours_and_the_reminders_follow_them()
    {
        var home = await Household.CreateAsync(app);
        (await TimesAsync(home, "14:30", 30)).Reminders.Single().InQuietHours.Should().BeFalse();

        await SucceedsAsync(QuietAsync(home, home.Manager, "13:00", "15:00"));

        (await TimesAsync(home, "14:30", 30)).Reminders.Single().Should().Be(new ReminderTime(30, $"{Friday}T14:00", true, $"{Friday}T12:59"));
        var seen = (await home.Child.Client.GetFromJsonAsync<FamilyResponse>("/api/families/mine"))!;
        (seen.QuietHoursStart, seen.QuietHoursEnd).Should().Be(("13:00", "15:00"));
        await IsAsync(QuietAsync(home, home.Adult, "20:00", "09:00"), HttpStatusCode.Forbidden);
        await IsAsync(QuietAsync(home, home.Manager, "20:00", "20:00"), HttpStatusCode.BadRequest);
        await IsAsync(QuietAsync(home, home.Manager, "late", "09:00"), HttpStatusCode.BadRequest);
        await SucceedsAsync(QuietAsync(home, home.Manager, null, null));
        (await TimesAsync(home, "14:30", 30)).QuietHoursStart.Should().Be("13:00", "a client that does not send them keeps them");
    }

    [Fact]
    public async Task A_Plan_is_created_with_its_reminders_and_they_stay_with_it_when_it_moves()
    {
        var home = await Household.CreateAsync(app);
        var id = await ScheduleAsync(home, home.Manager, Trip(home) with { Reminders = [new(1440), new(60, AtItsOwnTime: true)] });

        await SucceedsAsync(home.Manager.Client.PostAsJsonAsync($"/api/events/{id}/reschedule", new RescheduleEventRequest(Friday, "07:30", null, null, null, null, null)));

        (await RemindersAsync(home, id)).Should().Equal(new PlanReminder(60, true), new PlanReminder(1440));
        foreach (var wrong in new PlanReminder[][] { [new(0)], [new(30), new(30)] })
            await IsAsync(home.Manager.Client.PostAsJsonAsync("/api/events", Trip(home) with { Reminders = wrong }), HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task Only_an_adult_sends_a_reminder_in_quiet_hours()
    {
        var home = await Household.CreateAsync(app);
        var childs = Trip(home, home.Child.MemberId);
        await IsAsync(home.Child.Client.PostAsJsonAsync("/api/events", childs with { Reminders = [new(60, true)] }), HttpStatusCode.Forbidden);
        var id = await ScheduleAsync(home, home.Child, childs with { Reminders = [new(60)] });
        await IsAsync(SetAsync(home.Child, id, 60, true), HttpStatusCode.Forbidden);
        await IsAsync(home.Child.Client.PostAsJsonAsync($"/api/events/{id}/reminders", new AddReminderRequest(30, true)), HttpStatusCode.Forbidden);
        (await RemindersAsync(home, id)).Should().Equal(new PlanReminder(60));

        await SucceedsAsync(SetAsync(home.Adult, id, 60, true));
        (await RemindersAsync(home, id)).Should().Equal(new PlanReminder(60, true));
        await SucceedsAsync(SetAsync(home.Child, id, 60, false));
        (await RemindersAsync(home, id)).Should().Equal(new PlanReminder(60));

        await IsAsync(SetAsync(home.Adult, id, 45, true), HttpStatusCode.NotFound);
        await SucceedsAsync(home.Adult.Client.PostAsync($"/api/events/{id}/cancel", null));
        await IsAsync(SetAsync(home.Adult, id, 60, true), HttpStatusCode.Conflict);
    }

    private static ScheduleEventRequest Trip(Household home, params Guid[] people) =>
        new("Trip", home.Id, Friday, "07:00", null, null, null, null, people, null);

    private static async Task<Guid> ScheduleAsync(Household home, Person by, ScheduleEventRequest plan)
    {
        using var response = await by.Client.PostAsJsonAsync("/api/events", plan);
        response.StatusCode.Should().Be(HttpStatusCode.Created, await response.Content.ReadAsStringAsync());
        return (await response.Content.ReadFromJsonAsync<ScheduleEventResponse>())!.CalendarEventId;
    }

    private static async Task<ReminderTimesResponse> TimesAsync(Household home, string? time, int minutes) =>
        (await home.Child.Client.GetFromJsonAsync<ReminderTimesResponse>(
            $"/api/events/reminder-times?familyId={home.Id}&date={Friday}{(time is null ? "" : $"&time={time}")}&minutesBefore={minutes}"))!;

    private static async Task<IReadOnlyCollection<PlanReminder>> RemindersAsync(Household home, Guid id) =>
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events.Single(plan => plan.CalendarEventId == id).Reminders;

    private static Task<HttpResponseMessage> SetAsync(Person by, Guid id, int minutes, bool atItsOwnTime) =>
        by.Client.PutAsJsonAsync($"/api/events/{id}/reminders/{minutes}", new SetReminderRequest(atItsOwnTime));

    private static Task<HttpResponseMessage> QuietAsync(Household home, Person by, string? start, string? end) =>
        by.Client.PutAsJsonAsync($"/api/families/{home.Id}/settings",
            new UpdateFamilySettingsRequest("Synthetic household", "en", null, null, QuietHoursStart: start, QuietHoursEnd: end));

    private static async Task SucceedsAsync(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
    }

    private static async Task IsAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
    }
}
