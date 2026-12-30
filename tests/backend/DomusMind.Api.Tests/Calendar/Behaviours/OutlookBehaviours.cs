using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Jobs;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

/// <summary>
/// Outlook calendars through the API of the composed application, on PostgreSQL, with a simulated Microsoft. Each test checks a
/// Structured Behaviour, from its Given to every outcome of its Then, and the file cites it from a sidecar.
/// </summary>
[Collection(ComposedAppCollection.Name)]
public sealed class OutlookBehaviours(ComposedApp app)
{
    private static readonly DateTime Tomorrow = DateTime.UtcNow.Date.AddDays(1).AddHours(10);

    [Fact]
    public async Task Connecting_an_account_waits_for_its_first_sync_and_creates_no_Plan()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal", "Work");

        var connection = await ConnectAsync(home, account);

        (connection.Status, connection.AccountEmail, connection.ForwardHorizonDays, connection.ScheduledRefreshEnabled, connection.ScheduledRefreshIntervalMinutes)
            .Should().Be(("idle", account.Email, 90, true, 60));
        connection.Feeds.Should().HaveCount(2).And.NotContain(feed => feed.IsSelected);
        (await PlansAsync(home)).Should().BeEmpty();
    }

    [Fact]
    public async Task An_account_is_connected_once()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        var first = await ConnectAsync(home, account);

        await IsAsync(SendConnectAsync(home, home.Child, account), HttpStatusCode.Conflict);
        await SendConnectAsync(home, home.Adult, account);

        (await ConnectionsAsync(home)).Should().ContainSingle().Which.ConnectionId.Should().Be(first.ConnectionId);
    }

    [Fact]
    public async Task A_person_chooses_calendars_and_one_of_the_supported_horizons()
    {
        var home = await Household.CreateAsync(app);
        var connection = await ConnectAsync(home, new OutlookAccount("Personal", "Work"));

        foreach (var days in new[] { 30, 180, 365, 90 })
        {
            await IsAsync(ConfigureAsync(home, connection, days, "Work"), HttpStatusCode.OK);
            var saved = await OpenAsync(home, connection);
            saved.ForwardHorizonDays.Should().Be(days);
            saved.Feeds.Where(feed => feed.IsSelected).Select(feed => feed.CalendarName).Should().Equal("Work");
        }

        foreach (var days in new[] { 0, 7, 60, 366, -30 })
            await IsAsync(ConfigureAsync(home, connection, days, "Personal"), HttpStatusCode.BadRequest);
        var kept = await OpenAsync(home, connection);
        (kept.ForwardHorizonDays, kept.Feeds.Single(feed => feed.IsSelected).CalendarName).Should().Be((90, "Work"));
    }

    [Fact]
    public async Task A_sync_imports_the_selected_calendars_and_later_their_changes()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal", "Work", "Birthdays");
        var (dentist, review) = (account.Add("Personal", "Dentist", Tomorrow), account.Add("Work", "Review", Tomorrow.AddHours(2)));
        account.Add("Birthdays", "Not chosen", Tomorrow);
        account.Add("Work", "Far away", Tomorrow.AddDays(200));
        var connection = await ConnectAsync(home, account);
        await IsAsync(ConfigureAsync(home, connection, 90, "Personal", "Work"), HttpStatusCode.OK);

        var first = await SyncAsync(home, connection);

        (first.Status, first.SyncedFeedCount, first.ImportedEntryCount).Should().Be(("success", 2, 2));
        (await ShownAsync(home)).Should().BeEquivalentTo("Dentist", "Review");
        (await OpenAsync(home, connection)).LastSuccessfulSyncUtc.Should().NotBeNull();

        account.Calendars["Personal"][0] = dentist with { Title = "Dentist, moved" };
        account.Calendars["Work"][0] = review with { IsDeleted = true };
        await SyncAsync(home, connection);

        account.Requests.Should().BeEquivalentTo("full Personal", "full Work", "changes Personal", "changes Work");
        (await ShownAsync(home)).Should().Equal("Dentist, moved");
        (await PlansAsync(home)).Should().BeEmpty("an imported entry never becomes a Plan");
    }

    [Fact]
    public async Task Without_a_selected_calendar_a_sync_imports_nothing_and_ends_well()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Dentist", Tomorrow);
        var connection = await ConnectAsync(home, account);

        var result = await SyncAsync(home, connection);

        (result.Status, result.SelectedFeedCount, result.ImportedEntryCount).Should().Be(("success", 0, 0));
        (await ShownAsync(home)).Should().BeEmpty();
    }

    [Fact]
    public async Task A_deselected_calendar_stops_appearing_and_starts_again_from_nothing()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal", "Work");
        account.Add("Personal", "Dentist", Tomorrow);
        account.Add("Work", "Review", Tomorrow);
        var connection = await SyncedAsync(home, account, "Personal", "Work");

        await IsAsync(ConfigureAsync(home, connection, 90, "Personal"), HttpStatusCode.OK);

        (await ShownAsync(home)).Should().Equal("Dentist");
        await IsAsync(ConfigureAsync(home, connection, 90, "Personal", "Work"), HttpStatusCode.OK);
        account.Requests.Clear();
        await SyncAsync(home, connection);
        account.Requests.Should().Contain("full Work");
        (await ShownAsync(home)).Should().BeEquivalentTo("Dentist", "Review");
    }

    [Fact]
    public async Task Another_horizon_loads_the_new_window_from_the_start()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Dentist", Tomorrow);
        account.Add("Personal", "Holidays", Tomorrow.AddDays(120));
        var connection = await SyncedAsync(home, account, "Personal");
        (await ShownAsync(home, Tomorrow.AddDays(120))).Should().BeEmpty();

        await IsAsync(ConfigureAsync(home, connection, 180, "Personal"), HttpStatusCode.OK);
        (await ShownAsync(home)).Should().Equal(["Dentist"], "nothing is lost before the new load");
        await SyncAsync(home, connection);

        account.Requests.Should().Equal("full Personal", "full Personal");
        (await ShownAsync(home, Tomorrow.AddDays(120))).Should().Equal("Holidays");
    }

    [Fact]
    public async Task The_window_moves_with_the_days_so_that_new_events_keep_arriving()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Dentist", Tomorrow);
        var connection = await SyncedAsync(home, account, "Personal");
        // Ten days later, the last full load ends ten days before the horizon.
        var end = DateTime.UtcNow.AddDays(80);
        account.Loaded["Personal"] = (DateTime.UtcNow.AddDays(-11), end);
        await ExecuteAsync($"UPDATE calendar.external_calendar_feeds SET window_end_utc = now() + interval '80 days' WHERE connection_id = '{connection.ConnectionId}'");
        account.Add("Personal", "Summer camp", Tomorrow.AddDays(84));

        await SyncAsync(home, connection);

        (await ShownAsync(home, Tomorrow.AddDays(84))).Should().Equal("Summer camp");
        (await ShownAsync(home)).Should().Equal("Dentist");
        var window = (await OpenAsync(home, connection)).Feeds.Single().WindowEndUtc;
        await SyncAsync(home, connection);
        account.Requests.Should().Equal("full Personal", "full Personal", "changes Personal");
        (await OpenAsync(home, connection)).Feeds.Single().WindowEndUtc.Should().Be(window, "reading only the changes does not widen what was read");
    }

    [Fact]
    public async Task When_the_saved_position_is_lost_the_calendar_is_loaded_again_and_keeps_the_choices()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Interview", Tomorrow);
        var gone = account.Add("Personal", "Old", Tomorrow);
        var connection = await SyncedAsync(home, account, "Personal");
        await ExecuteAsync($"UPDATE calendar.external_calendar_entries SET sharing_override_mode = 'label', sharing_override_label = 'Work' WHERE connection_id = '{connection.ConnectionId}' AND title = 'Interview'");
        account.CursorIsGone = true;

        account.Failing.Add("Personal");
        await SyncAsync(home, connection);
        (await ShownAsync(home)).Should().BeEquivalentTo(["Work", "Old"], "a load that fails erases nothing");

        account.Failing.Clear();
        account.Calendars["Personal"].Remove(gone);
        (await SyncAsync(home, connection)).Status.Should().Be("success");
        (await ShownAsync(home)).Should().Equal("Work");
    }

    [Fact]
    public async Task A_connection_reports_a_partial_a_total_and_an_authorization_failure()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal", "Work");
        account.Add("Personal", "Dentist", Tomorrow);
        account.Failing.Add("Work");
        var connection = await SyncedAsync(home, account, "Personal", "Work");

        var partial = await OpenAsync(home, connection);
        partial.Status.Should().Be("partial_failure");
        partial.LastErrorMessage.Should().NotBeNullOrWhiteSpace();
        (await ShownAsync(home)).Should().Equal("Dentist");

        account.Failing.Add("Personal");
        await SyncAsync(home, connection);
        var failed = await OpenAsync(home, connection);
        failed.Status.Should().Be("failed");
        failed.LastErrorMessage.Should().NotBeNullOrWhiteSpace();

        account.Expired = true;
        await IsAsync(SendSyncAsync(home, connection), HttpStatusCode.UnprocessableEntity);
        var expired = await OpenAsync(home, connection);
        expired.Status.Should().Be("auth_expired");
        expired.LastErrorMessage.Should().NotBeNullOrWhiteSpace();
        (await ShownAsync(home)).Should().Equal("Dentist");

        account.Expired = false;
        account.Failing.Clear();
        var again = await ConnectAsync(home, account);
        (again.ConnectionId, again.Status, again.LastErrorMessage).Should().Be((connection.ConnectionId, "idle", null));
        again.Feeds.Should().HaveCount(2).And.OnlyContain(feed => feed.IsSelected, "reconnecting keeps the choices");
        (await ConnectionsAsync(home)).Should().ContainSingle();
        account.Add("Work", "Review", Tomorrow);
        await RefreshAsync();
        (await OpenAsync(home, connection)).Status.Should().Be("success");
        (await ShownAsync(home)).Should().BeEquivalentTo("Dentist", "Review");
    }

    [Fact]
    public async Task Two_syncs_of_a_connection_do_not_run_at_once_and_it_shows_that_it_is_syncing()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Dentist", Tomorrow);
        var connection = await ConnectAsync(home, account);
        await IsAsync(ConfigureAsync(home, connection, 90, "Personal"), HttpStatusCode.OK);
        var during = "";
        account.DuringLoad = async () =>
        {
            account.DuringLoad = null;
            await IsAsync(SendSyncAsync(home, connection), HttpStatusCode.Conflict);
            during = (await OpenAsync(home, connection)).Status;
        };

        (await SyncAsync(home, connection)).ImportedEntryCount.Should().Be(1);

        during.Should().Be("syncing");
        account.Requests.Should().Equal("full Personal");
    }

    [Fact]
    public async Task Disconnecting_removes_the_connection_and_its_entries_and_keeps_the_Plans()
    {
        var home = await Household.CreateAsync(app);
        var account = new OutlookAccount("Personal");
        account.Add("Personal", "Dentist", Tomorrow);
        var connection = await SyncedAsync(home, account, "Personal");
        await home.PlanAsync(home.Manager);

        await IsAsync(home.Adult.Client.DeleteAsync($"{Route(home, home.Adult)}/{connection.ConnectionId}"), HttpStatusCode.NoContent);

        (await ConnectionsAsync(home)).Should().BeEmpty();
        (await ShownAsync(home)).Should().BeEmpty();
        (await PlansAsync(home)).Should().ContainSingle();
        account.Calendars["Personal"].Should().ContainSingle("nothing changes at the provider");
        await IsAsync(home.Adult.Client.DeleteAsync($"{Route(home, home.Adult)}/{Guid.NewGuid()}"), HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task The_background_refresh_updates_stale_connections_skips_fresh_ones_and_survives_a_failure()
    {
        var home = await Household.CreateAsync(app);
        var (stale, fresh, broken) = (new OutlookAccount("Personal"), new OutlookAccount("Personal"), new OutlookAccount("Personal"));
        var connections = new List<ExternalCalendarConnectionDetailResponse>();
        foreach (var account in new[] { broken, stale, fresh }) connections.Add(await SyncedAsync(home, account, "Personal"));
        foreach (var account in new[] { broken, stale, fresh }) account.Requests.Clear();
        stale.Add("Personal", "New meeting", Tomorrow);
        broken.Expired = true;
        await ExecuteAsync("UPDATE calendar.external_calendar_connections SET scheduled_refresh_enabled = false WHERE "
            + $"id NOT IN ('{connections[0].ConnectionId}', '{connections[1].ConnectionId}', '{connections[2].ConnectionId}')", many: true);
        await ExecuteAsync("UPDATE calendar.external_calendar_connections SET next_scheduled_sync_utc = now() - interval '1 minute' WHERE "
            + $"id IN ('{connections[0].ConnectionId}', '{connections[1].ConnectionId}')", many: true);

        await RefreshAsync();

        (await ShownAsync(home)).Should().Equal("New meeting");
        fresh.Requests.Should().BeEmpty();
        (await OpenAsync(home, connections[0])).Status.Should().Be("auth_expired");
        (await OpenAsync(home, connections[1])).LastSuccessfulSyncUtc.Should().BeAfter(connections[1].LastSuccessfulSyncUtc!.Value);
    }

    internal static string Route(Household home, Person person) => $"/api/families/{home.Id}/members/{person.MemberId}/external-calendar-connections";

    internal static Task<HttpResponseMessage> SendConnectAsync(Household home, Person person, OutlookAccount account) =>
        person.Client.PostAsJsonAsync($"{Route(home, person)}/outlook",
            new ConnectOutlookAccountRequest(account.Key, "state", "https://app.example.test/callback", null, null));

    internal static async Task<ExternalCalendarConnectionDetailResponse> ConnectAsync(Household home, OutlookAccount account) =>
        await ReadAsync<ExternalCalendarConnectionDetailResponse>(SendConnectAsync(home, home.Adult, account));

    internal static Task<HttpResponseMessage> ConfigureAsync(Household home, ExternalCalendarConnectionDetailResponse connection, int days, params string[] calendars) =>
        home.Adult.Client.PutAsJsonAsync($"{Route(home, home.Adult)}/{connection.ConnectionId}", new ConfigureExternalCalendarConnectionRequest(
            [.. calendars.Select(name => new ExternalCalendarSelectionRequest(name, name, true))], days, true, 60));

    internal static Task<HttpResponseMessage> SendSyncAsync(Household home, ExternalCalendarConnectionDetailResponse connection) =>
        home.Adult.Client.PostAsJsonAsync($"{Route(home, home.Adult)}/{connection.ConnectionId}/sync", new SyncExternalCalendarConnectionRequest("manual"));

    internal static Task<SyncExternalCalendarConnectionResponse> SyncAsync(Household home, ExternalCalendarConnectionDetailResponse connection) =>
        ReadAsync<SyncExternalCalendarConnectionResponse>(SendSyncAsync(home, connection));

    internal static async Task<ExternalCalendarConnectionDetailResponse> SyncedAsync(Household home, OutlookAccount account, params string[] calendars)
    {
        var connection = await ConnectAsync(home, account);
        await IsAsync(ConfigureAsync(home, connection, 90, calendars), HttpStatusCode.OK);
        await SyncAsync(home, connection);
        return await OpenAsync(home, connection);
    }

    internal static async Task<ExternalCalendarConnectionDetailResponse> OpenAsync(Household home, ExternalCalendarConnectionDetailResponse connection) =>
        (await home.Adult.Client.GetFromJsonAsync<ExternalCalendarConnectionDetailResponse>($"{Route(home, home.Adult)}/{connection.ConnectionId}"))!;

    private static async Task<ExternalCalendarConnectionSummaryResponse[]> ConnectionsAsync(Household home) =>
        (await home.Adult.Client.GetFromJsonAsync<ExternalCalendarConnectionSummaryResponse[]>(Route(home, home.Adult)))!;

    /// <summary>The titles that another person of the household sees in the shared Agenda, and the owner in their own.</summary>
    private static async Task<string[]> ShownAsync(Household home, DateTime? day = null)
    {
        var date = (day ?? Tomorrow).ToString("yyyy-MM-dd");
        var week = (await home.Manager.Client.GetFromJsonAsync<WeeklyGridResponse>($"/api/families/{home.Id}/weekly-grid?weekStart={date}"))!;
        var shared = week.Members.Single(member => member.MemberId == home.Adult.MemberId).Cells.Single(cell => cell.Date == date).Events.Select(entry => entry.Title).ToArray();
        var own = (await home.Adult.Client.GetFromJsonAsync<MemberAgendaResponse>(
            $"/api/families/{home.Id}/members/{home.Adult.MemberId}/agenda?from={date}&to={date}"))!.Items.Where(item => item.Type == "external-calendar-entry").Select(item => item.Title);
        own.Should().BeEquivalentTo(shared);
        return shared;
    }

    private static async Task<IReadOnlyCollection<FamilyTimelineEventItem>> PlansAsync(Household home) =>
        (await home.Manager.Client.GetFromJsonAsync<FamilyTimelineResponse>($"/api/events?familyId={home.Id}"))!.Events;

    private Task RefreshAsync() =>
        app.Services.GetServices<IHostedService>().OfType<ExternalCalendarRefreshWorker>().Single().ProcessDueConnectionsAsync(default);

    private async Task ExecuteAsync(string sql, bool many = false)
    {
        using var scope = app.Services.CreateScope();
        var changed = await scope.ServiceProvider.GetRequiredService<CalendarDbContext>().Database.ExecuteSqlRawAsync(sql);
        if (!many) changed.Should().Be(1);
    }

    internal static async Task<T> ReadAsync<T>(Task<HttpResponseMessage> request)
    {
        using var response = await request;
        response.IsSuccessStatusCode.Should().BeTrue($"{(int)response.StatusCode}: {await response.Content.ReadAsStringAsync()}");
        return (await response.Content.ReadFromJsonAsync<T>())!;
    }

    internal static async Task IsAsync(Task<HttpResponseMessage> request, HttpStatusCode expected)
    {
        using var response = await request;
        response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
    }
}
