using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Lists.Contracts;
using FluentAssertions;
using static DomusMind.Api.Tests.Calendar.Behaviours.OutlookBehaviours;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>What each person sees in the shared and in the personal Agenda, through the API of the composed application, on PostgreSQL.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class SharedAgendaBehaviours(ComposedApp app)
{
    private static readonly DateTime Tomorrow = DateTime.UtcNow.Date.AddDays(1).AddHours(10);
    private static readonly string Day = Tomorrow.ToString("yyyy-MM-dd");

    [Fact]
    public async Task The_Agenda_of_a_day_has_the_entries_of_every_source_and_tells_them_apart()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, "Dentist", home.Adult.MemberId);
        await IsAsync(home.Manager.Client.PostAsJsonAsync("/api/tasks", new CreateTaskRequest("Pay school", home.Id, null, Day, null, null, null)), HttpStatusCode.Created);
        await IsAsync(home.Manager.Client.PostAsJsonAsync("/api/routines", new CreateRoutineRequest("Feed the cat", home.Id, "Household", "#A9BCF5", "Daily", [], [], null, null, null, [], null)), HttpStatusCode.Created);
        await ListItemAsync(home, "Buy bread");
        await ImportAsync(home, "Stand-up");

        var week = await WeekAsync(home, home.Child);

        var shared = week.SharedCells.Single(cell => cell.Date == Day);
        shared.Tasks.Select(task => task.Title).Should().Equal("Pay school");
        shared.Routines.Select(routine => routine.Name).Should().Equal("Feed the cat");
        shared.ListItems.Select(item => item.Title).Should().Equal("Buy bread");
        Events(week, home.Adult).Select(entry => entry.Title).Should().BeEquivalentTo("Dentist", "Stand-up");
    }

    [Fact]
    public async Task Another_person_sees_an_imported_event_with_its_details_and_as_read_only()
    {
        var home = await Household.CreateAsync(app);
        await ImportAsync(home, "Stand-up");

        var entry = Events(await WeekAsync(home, home.Child), home.Adult).Should().ContainSingle().Subject;

        (entry.Title, entry.Time, entry.IsReadOnly, entry.ProviderLabel, entry.Location).Should().Be(("Stand-up", "10:00", true, "Outlook", "Room 1"));
    }

    [Fact]
    public async Task An_imported_event_is_on_the_day_and_at_the_hour_of_the_household()
    {
        var home = await Household.CreateAsync(app);
        (await home.Manager.Client.PutAsJsonAsync($"/api/families/{home.Id}/settings/time-zone", new ConfirmFamilyTimeZoneRequest("Europe/Madrid"))).EnsureSuccessStatusCode();
        // At 23:30 in universal time it is already the next day in Madrid, in summer and in winter.
        var starts = Tomorrow.Date.AddHours(23.5);
        var local = TimeZoneInfo.ConvertTimeFromUtc(starts, TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid"));
        local.Date.Should().Be(Tomorrow.Date.AddDays(1));
        var flight = (local.ToString("yyyy-MM-dd"), "Night flight", (string?)local.ToString("HH:mm"));
        var holiday = (Day, "Holiday", (string?)null);
        var account = new OutlookAccount("Personal");
        var allDay = account.Add("Personal", "Holiday", Tomorrow.Date) with { IsAllDay = true, EndsAtUtc = Tomorrow.Date.AddDays(1) };
        account.Calendars["Personal"] = [allDay];
        account.Add("Personal", "Night flight", starts);
        await SyncedAsync(home, account, "Personal");

        // The owner reads their own row of the same Agenda.
        foreach (var person in new[] { home.Child, home.Adult })
        {
            var row = (await WeekAsync(home, person)).Members.Single(member => member.MemberId == home.Adult.MemberId);
            var shown = row.Cells.SelectMany(cell => cell.Events.Select(entry => (cell.Date, entry))).ToArray();
            shown.Select(at => (at.Date, at.entry.Title, at.entry.Time)).Should().BeEquivalentTo([holiday, flight]);
            foreach (var (date, entry) in shown)
            {
                var detail = (await person.Client.GetFromJsonAsync<GetExternalCalendarEntryResponse>(
                    $"/api/families/{home.Id}/members/{home.Adult.MemberId}/external-calendar-entries/{entry.EventId}"))!;
                (detail.Date, detail.Title, detail.Time).Should().Be((date, entry.Title, entry.Time));
            }
        }
    }

    [Theory]
    [InlineData("private")]
    [InlineData("")]
    public async Task A_private_event_or_one_of_unknown_privacy_is_only_busy_time(string sensitivity)
    {
        var home = await Household.CreateAsync(app);
        await ImportAsync(home, "Medical test", sensitivity);

        foreach (var person in new[] { home.Manager, home.Child, home.Adult })
            await ShowsOnlyAsync(home, person, "Busy", "Medical test");
    }

    [Fact]
    public async Task The_owner_chooses_the_detail_of_a_calendar_and_of_one_event()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Work");
        account.Add("Work", "Salary review", Tomorrow);
        account.Add("Work", "Team lunch", Tomorrow.AddHours(3));
        var connection = await SyncedAsync(home, account, "Work");
        var lunch = Events(await WeekAsync(home, home.Adult), home.Adult).Single(entry => entry.Title == "Team lunch").EventId;
        var route = $"{Route(home, home.Adult)}/{connection.ConnectionId}";
        var feed = $"{route}/feeds/{connection.Feeds.Single().FeedId}/sharing";

        foreach (var other in new[] { home.Manager, home.Child })
            await IsAsync(other.Client.PutAsJsonAsync(feed, new CalendarSharingRequest("full", null)), HttpStatusCode.Forbidden);
        await IsAsync(home.Adult.Client.PutAsJsonAsync(feed, new CalendarSharingRequest("label", "Work")), HttpStatusCode.NoContent);
        await ShowsOnlyAsync(home, home.Manager, "Work", "Salary review", "Team lunch");

        await IsAsync(home.Adult.Client.PutAsJsonAsync($"{route}/entries/{lunch}/sharing", new CalendarSharingRequest("full", null)), HttpStatusCode.NoContent);
        Events(await WeekAsync(home, home.Manager), home.Adult).Select(entry => (entry.Title, entry.Time)).Should().BeEquivalentTo([("Work", "10:00"), ("Team lunch", "13:00")]);
        await SyncAsync(home, connection);
        Events(await WeekAsync(home, home.Manager), home.Adult).Select(entry => entry.Title).Should().BeEquivalentTo(["Work", "Team lunch"], "a sync keeps the choices");
        account.Calendars["Work"].Select(entry => entry.Title).Should().Equal("Salary review", "Team lunch");
    }

    [Fact]
    public async Task The_personal_Agenda_has_the_Plans_of_the_person_and_the_ones_for_nobody_in_particular()
    {
        var home = await Household.CreateAsync(app);
        await PlanAsync(home, "Mine", home.Adult.MemberId);
        await PlanAsync(home, "Everybody");
        await PlanAsync(home, "Of another", home.Child.MemberId);
        await ImportAsync(home, "Stand-up");

        var items = await PersonalAsync(home, home.Adult, home.Adult);

        items.Where(item => item.Type == "event").Select(item => item.Title).Should().BeEquivalentTo("Mine", "Everybody");
        var imported = items.Single(item => item.Type == "external-calendar-entry");
        (imported.Title, imported.ProviderLabel, imported.IsReadOnly).Should().Be(("Stand-up", "Outlook", true));
    }

    [Fact]
    public async Task A_manager_sees_the_state_of_a_connection_and_nothing_in_it()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Secret calendar");
        account.Add("Secret calendar", "Salary review", Tomorrow);
        var connection = await SyncedAsync(home, account, "Secret calendar");
        account.Expired = true;
        await IsAsync(SendSyncAsync(home, connection), HttpStatusCode.UnprocessableEntity);
        var statuses = $"/api/families/{home.Id}/external-calendar-statuses";

        var seen = await home.Manager.Client.GetStringAsync(statuses);

        seen.Should().Contain(home.Adult.MemberId.ToString()).And.Contain("auth_expired").And.NotContainAny(account.Email, "Secret calendar", "Salary review");
        await IsAsync(home.Child.Client.GetAsync(statuses), HttpStatusCode.Forbidden);
        await IsAsync(home.Child.Client.GetAsync(Route(home, home.Adult)), HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_person_syncs_all_their_calendars_in_one_action()
    {
        var home = await Household.CreateAsync(app);
        var accounts = new[] { new OutlookAccount("A"), new OutlookAccount("B"), new OutlookAccount("C") };
        foreach (var account in accounts) await SyncedAsync(home, account, account.Calendars.Keys.Single());
        accounts[0].Add("A", "Swimming", Tomorrow);
        accounts[1].Expired = true;
        accounts[2].Add("C", "Dinner", Tomorrow);

        var result = await ReadAsync<SyncMemberExternalCalendarConnectionsResponse>(home.Adult.Client.PostAsJsonAsync(
            $"{Route(home, home.Adult)}/sync", new SyncMemberExternalCalendarConnectionsRequest("manual")));

        (result.RequestedConnectionCount, result.AcceptedConnectionCount).Should().Be((3, 2));
        Events(await WeekAsync(home, home.Child), home.Adult).Select(entry => entry.Title).Should().BeEquivalentTo("Swimming", "Dinner");
    }

    private static async Task ShowsOnlyAsync(Household home, Person viewer, string label, params string[] hidden)
    {
        foreach (var address in new[] { WeekRoute(home), PersonalRoute(home, home.Adult) })
            (await viewer.Client.GetStringAsync(address)).Should().Contain($"\"title\":\"{label}\"").And.NotContainAny([.. hidden, "Room 1", "outlook.example.test"]);
    }

    private static async Task ImportAsync(Household home, string title, string sensitivity = "normal")
    {
        var account = new OutlookAccount("Personal");
        account.Add("Personal", title, Tomorrow, sensitivity);
        await SyncedAsync(home, account, "Personal");
    }

    private static Task PlanAsync(Household home, string title, params Guid[] people) =>
        IsAsync(home.Manager.Client.PostAsJsonAsync("/api/events", home.PlanFor(people) with { Title = title, Date = Day }), HttpStatusCode.Created);

    private static async Task ListItemAsync(Household home, string name)
    {
        var list = await ReadAsync<CreateListResponse>(home.Manager.Client.PostAsJsonAsync("/api/shared-lists", new CreateListRequest(home.Id, "Shopping", null, null, null)));
        var item = await ReadAsync<AddItemToListResponse>(home.Manager.Client.PostAsJsonAsync($"/api/shared-lists/{list.ListId}/items", new AddItemToListRequest(name, null, null)));
        await IsAsync(home.Manager.Client.PatchAsJsonAsync($"/api/shared-lists/{list.ListId}/items/{item.ItemId}/temporal", new { dueDate = Day }), HttpStatusCode.OK);
    }

    private static string WeekRoute(Household home) => $"/api/families/{home.Id}/weekly-grid?weekStart={Day}";

    private static string PersonalRoute(Household home, Person person) => $"/api/families/{home.Id}/members/{person.MemberId}/agenda?from={Day}&to={Day}";

    private static async Task<WeeklyGridResponse> WeekAsync(Household home, Person viewer) =>
        (await viewer.Client.GetFromJsonAsync<WeeklyGridResponse>(WeekRoute(home)))!;

    private static IReadOnlyCollection<WeeklyGridEventItem> Events(WeeklyGridResponse week, Person person) =>
        week.Members.Single(row => row.MemberId == person.MemberId).Cells.Single(cell => cell.Date == Day).Events;

    private static async Task<IReadOnlyCollection<MemberAgendaItem>> PersonalAsync(Household home, Person viewer, Person person) =>
        (await viewer.Client.GetFromJsonAsync<MemberAgendaResponse>(PersonalRoute(home, person)))!.Items;
}
