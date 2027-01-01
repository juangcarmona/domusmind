using System.Net;
using System.Net.Http.Json;
using DomusMind.Api.Tests.Guardrails;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Integrations.Google;
using Microsoft.AspNetCore.WebUtilities;
using static DomusMind.Api.Tests.Calendar.Behaviours.OutlookBehaviours;

namespace DomusMind.Api.Tests.Calendar.Behaviours;

[Collection(ComposedAppCollection.Name)]
public sealed class GoogleCalendarBehaviours(ComposedApp app)
{
    internal const string Callback = "https://app.example.test/settings/oauth/google-calendar/callback";
    private static readonly DateTime Tomorrow = DateTime.UtcNow.Date.AddDays(1).AddHours(10);

    [Fact]
    public async Task An_adult_connects_selected_Google_calendars_alongside_Outlook_and_controls_the_audience()
    {
        var home = await Household.CreateAsync(app);
        var outlook = new OutlookAccount("Work");
        outlook.Add("Work", "Outlook meeting", Tomorrow);
        await SyncedAsync(home, outlook, "Work");

        var baseRoute = Route(home, home.Adult);
        var connections = new List<ExternalCalendarConnectionDetailResponse>();
        for (var index = 0; index < 3; index++)
        {
            var authorize = await home.Adult.Client.GetFromJsonAsync<GoogleCalendarAuthorizationResponse>(
                QueryHelpers.AddQueryString($"{baseRoute}/google/auth-url", "redirectUri", Callback));
            var state = QueryHelpers.ParseQuery(new Uri(authorize!.AuthorizationUrl).Query)["state"].ToString();
            Assert.False(string.IsNullOrWhiteSpace(state));
            var request = new ConnectGoogleCalendarRequest(Guid.NewGuid().ToString("N"), state, Callback, null);
            var connection = await ReadAsync<ExternalCalendarConnectionDetailResponse>(
                home.Adult.Client.PostAsJsonAsync($"{baseRoute}/google", request));
            Assert.Equal("google", connection.Provider);
            Assert.False(Assert.Single(connection.Feeds).IsSelected);
            await IsAsync(home.Adult.Client.PostAsJsonAsync($"{baseRoute}/google", request), HttpStatusCode.BadRequest);

            await IsAsync(ConfigureAsync(home, connection, 90, "primary"), HttpStatusCode.OK);
            Assert.Equal("success", (await SyncAsync(home, connection)).Status);
            connections.Add(await OpenAsync(home, connection));
        }

        Assert.Equal(3, connections.Select(connection => connection.AccountEmail).Distinct().Count());
        var connected = connections[0];
        var feed = Assert.Single(connected.Feeds);
        Assert.True(feed.ShareWithHousehold);
        var failingRefresh = connections[2];
        Wire.UnavailableAccounts.TryAdd(failingRefresh.AccountEmail, 0);
        try { Assert.NotEqual("success", (await SyncAsync(home, failingRefresh)).Status); }
        finally { Wire.UnavailableAccounts.TryRemove(failingRefresh.AccountEmail, out _); }

        var date = Tomorrow.ToString("yyyy-MM-dd");
        var agenda = await home.Adult.Client.GetFromJsonAsync<MemberAgendaResponse>(
            $"/api/families/{home.Id}/members/{home.Adult.MemberId}/agenda?from={date}&to={date}");
        Assert.Equal(3, agenda!.Items.Count(item => item.Title == "Google appointment"));
        Assert.Contains(agenda.Items, item => item.Title == "Outlook meeting");

        Assert.Equal(3, (await SharedTitlesAsync(home, date)).Count(title => title == "Google appointment"));
        await IsAsync(home.Adult.Client.PutAsJsonAsync($"{baseRoute}/{connected.ConnectionId}/feeds/{feed.FeedId}/sharing",
            new CalendarSharingRequest("full", null, false)), HttpStatusCode.NoContent);
        Assert.Equal(2, (await SharedTitlesAsync(home, date)).Count(title => title == "Google appointment"));
        Assert.Equal(3, (await SharedTitlesAsync(home, date, home.Adult, home.Adult.MemberId))
            .Count(title => title == "Google appointment"));
        Assert.Equal(2, (await SharedTitlesAsync(home, date, home.Manager, home.Adult.MemberId)).Count(title => title == "Google appointment"));
        await IsAsync(home.Adult.Client.PutAsJsonAsync($"{baseRoute}/{connected.ConnectionId}/feeds/{feed.FeedId}/sharing",
            new CalendarSharingRequest("label", "Personal", true)), HttpStatusCode.NoContent);
        Assert.Contains("Personal", await SharedTitlesAsync(home, date));
        await IsAsync(home.Adult.Client.DeleteAsync($"{baseRoute}/{connected.ConnectionId}"), HttpStatusCode.NoContent);
        Assert.DoesNotContain("Personal", await SharedTitlesAsync(home, date));
    }

    private static async Task<string[]> SharedTitlesAsync(Household home, string date, Person? person = null, Guid? personalMemberId = null)
    {
        var path = $"/api/families/{home.Id}/weekly-grid?weekStart={date}";
        if (personalMemberId.HasValue)
            path = QueryHelpers.AddQueryString(path, "personalMemberId", personalMemberId.Value.ToString());
        var grid = await (person ?? home.Manager).Client.GetFromJsonAsync<WeeklyGridResponse>(path);
        return grid!.Members.Single(member => member.MemberId == home.Adult.MemberId).Cells
            .SelectMany(cell => cell.Events).Select(item => item.Title).ToArray();
    }

    internal sealed class Wire : HttpMessageHandler
    {
        internal static System.Collections.Concurrent.ConcurrentDictionary<string, byte> UnavailableAccounts { get; } = new();
        protected override async Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            object body;
            switch (request.RequestUri!.AbsolutePath)
            {
                case "/token":
                    var form = QueryHelpers.ParseQuery(await request.Content!.ReadAsStringAsync(ct));
                    var account = form.TryGetValue("code", out var code) ? code.ToString() : form["refresh_token"].ToString();
                    body = new
                    {
                        access_token = account,
                        refresh_token = account,
                        token_type = "Bearer",
                        scope = $"openid {GoogleCalendarOAuthClient.CalendarListScope} {GoogleCalendarOAuthClient.CalendarEventsScope}",
                    };
                    break;
                case "/v1/userinfo":
                    var subject = request.Headers.Authorization!.Parameter!;
                    body = new { sub = subject, email = $"{subject}@example.test", email_verified = true };
                    break;
                case "/calendar/v3/users/me/calendarList":
                    body = new { kind = "calendar#calendarList", items = new[]
                    {
                        new { id = "primary", summary = "Google", primary = true, accessRole = "owner" },
                    } };
                    break;
                case "/calendar/v3/calendars/primary/events":
                    if (UnavailableAccounts.ContainsKey($"{request.Headers.Authorization?.Parameter}@example.test"))
                        return new HttpResponseMessage(HttpStatusCode.ServiceUnavailable);
                    body = new { kind = "calendar#events", timeZone = "UTC", items = new[]
                    {
                        new
                        {
                            id = "appointment", summary = "Google appointment", status = "confirmed",
                            start = new { dateTime = Tomorrow }, end = new { dateTime = Tomorrow.AddHours(1) },
                        },
                    } };
                    break;
                default:
                    return new HttpResponseMessage(HttpStatusCode.BadRequest);
            }

            return new HttpResponseMessage(HttpStatusCode.OK) { Content = JsonContent.Create(body) };
        }
    }
}
