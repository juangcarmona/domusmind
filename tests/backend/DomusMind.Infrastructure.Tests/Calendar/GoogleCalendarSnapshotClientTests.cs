using System.Net;
using System.Text;
using DomusMind.Modules.Calendar.Integrations.Google;
using Microsoft.AspNetCore.WebUtilities;
using Xunit;

namespace DomusMind.Infrastructure.Tests.Calendar;

public sealed class GoogleCalendarSnapshotClientTests
{
    [Fact]
    public async Task Snapshot_paginates_and_maps_all_day_events_and_cancelled_occurrences()
    {
        using var transport = new Responses(
            """
            {"kind":"calendar#events","timeZone":"Europe/Madrid","nextPageToken":"a+/=","items":[
              {"id":"birthday","summary":"Birthday","visibility":"private",
               "start":{"date":"2026-03-29"},"end":{"date":"2026-03-30"}}]}
            """,
            """
            {"kind":"calendar#events","timeZone":"Europe/Madrid","items":[
              {"id":"occurrence","recurringEventId":"series","status":"cancelled"}]}
            """);
        using var client = new HttpClient(transport);
        var snapshots = new GoogleCalendarSnapshotClient(client);
        var pages = await snapshots.GetEventsAsync("token", "team/calendar@example.org",
            new DateTime(2026, 3, 1, 0, 0, 0, DateTimeKind.Utc),
            new DateTime(2026, 4, 1, 0, 0, 0, DateTimeKind.Utc), default)
            .ToListAsync();

        Assert.Equal(2, pages.Count);
        Assert.False(pages[0].IsLastPage);
        Assert.True(pages[1].IsLastPage);
        Assert.Null(pages[1].NextDeltaToken);
        var allDay = Assert.Single(pages[0].Events);
        Assert.True(allDay.IsAllDay);
        Assert.Equal("private", allDay.Sensitivity);
        Assert.Equal(new DateTime(2026, 3, 28, 23, 0, 0, DateTimeKind.Utc), allDay.StartsAtUtc);
        Assert.Equal(new DateTime(2026, 3, 29, 22, 0, 0, DateTimeKind.Utc), allDay.EndsAtUtc);
        var deleted = Assert.Single(pages[1].Events);
        Assert.Equal("occurrence", deleted.ExternalEventId);
        Assert.Equal("series", deleted.SeriesMasterId);
        Assert.True(deleted.IsDeleted);
        Assert.Contains("team%2Fcalendar%40example.org", transport.Requests[0].AbsolutePath);
        Assert.Equal("true", QueryHelpers.ParseQuery(transport.Requests[0].Query)["singleEvents"].ToString());
        Assert.Equal("a+/=", QueryHelpers.ParseQuery(transport.Requests[1].Query)["pageToken"].ToString());
    }

    [Fact]
    public async Task Calendar_selection_omits_free_busy_only_calendars()
    {
        using var transport = new Responses(
            """
            {"kind":"calendar#calendarList","items":[
              {"id":"primary","summary":"Original","summaryOverride":"My label","primary":true,"accessRole":"owner"},
              {"id":"free-busy","accessRole":"freeBusyReader"}]}
            """);
        using var client = new HttpClient(transport);
        var snapshots = new GoogleCalendarSnapshotClient(client);

        var calendar = Assert.Single(await snapshots.GetCalendarsAsync("token", default));

        Assert.Equal("primary", calendar.CalendarId);
        Assert.Equal("My label", calendar.CalendarName);
        Assert.True(calendar.IsDefault);
    }

    [Fact]
    public async Task MalformedProviderPageCannotBecomeAnEmptyAuthoritativeSnapshot()
    {
        using var transport = new Responses("{}");
        using var client = new HttpClient(transport);
        var now = new DateTime(2026, 12, 30, 0, 0, 0, DateTimeKind.Utc);

        await Assert.ThrowsAsync<InvalidDataException>(async () =>
            await new GoogleCalendarSnapshotClient(client).GetEventsAsync("token", "calendar", now,
                now.AddDays(1), default).ToListAsync());
    }

    private sealed class Responses(params string[] pages) : HttpMessageHandler
    {
        private readonly Queue<string> _pages = new(pages);
        internal List<Uri> Requests { get; } = [];

        protected override Task<HttpResponseMessage> SendAsync(HttpRequestMessage request, CancellationToken ct)
        {
            Assert.Equal(HttpMethod.Get, request.Method);
            Assert.Equal("Bearer", request.Headers.Authorization?.Scheme);
            Requests.Add(request.RequestUri!);
            return Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(_pages.Dequeue(), Encoding.UTF8, "application/json"),
            });
        }
    }
}
