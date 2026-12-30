using System.Globalization;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Runtime.CompilerServices;
using Microsoft.AspNetCore.WebUtilities;

namespace DomusMind.Modules.Calendar.Integrations.Google;

internal sealed class GoogleCalendarSnapshotClient(HttpClient client)
{
    internal async Task<IReadOnlyCollection<ExternalCalendarProviderCalendar>> GetCalendarsAsync(
        string accessToken, CancellationToken ct)
    {
        var calendars = new List<ExternalCalendarProviderCalendar>();
        await foreach (var page in ReadPagesAsync<CalendarItem>(
            "users/me/calendarList", "calendar#calendarList", new Dictionary<string, string?>(), accessToken, ct))
        {
            foreach (var calendar in page.Items ?? [])
            {
                if (calendar.AccessRole is not ("owner" or "writer" or "reader"))
                    continue;

                var id = Required(calendar.Id);
                calendars.Add(new(id, calendar.SummaryOverride ?? calendar.Summary ?? id,
                    calendar.Primary, calendar.BackgroundColor));
            }
        }

        return calendars;
    }

    internal async IAsyncEnumerable<ExternalCalendarProviderDeltaPage> GetEventsAsync(
        string accessToken, string calendarId, DateTime windowStartUtc, DateTime windowEndUtc,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var path = $"calendars/{Uri.EscapeDataString(calendarId)}/events";
        var query = new Dictionary<string, string?>
        {
            ["timeMin"] = windowStartUtc.ToString("O", CultureInfo.InvariantCulture),
            ["timeMax"] = windowEndUtc.ToString("O", CultureInfo.InvariantCulture),
            ["singleEvents"] = "true",
            ["showDeleted"] = "true",
        };

        await foreach (var page in ReadPagesAsync<EventItem>(path, "calendar#events", query, accessToken, ct))
        {
            var events = (page.Items ?? []).Select(item => MapEvent(item, page.TimeZone)).ToArray();
            yield return new(events, null, page.NextPageToken is null);
        }
    }

    private async IAsyncEnumerable<Page<T>> ReadPagesAsync<T>(
        string path, string kind, Dictionary<string, string?> query, string accessToken,
        [EnumeratorCancellation] CancellationToken ct)
    {
        var tokens = new HashSet<string>(StringComparer.Ordinal);
        string? token = null;
        do
        {
            query["pageToken"] = token;
            var url = QueryHelpers.AddQueryString($"https://www.googleapis.com/calendar/v3/{path}", query);
            using var request = new HttpRequestMessage(HttpMethod.Get, url);
            request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", accessToken);
            using var response = await client.SendAsync(request, ct);
            response.EnsureSuccessStatusCode();
            var page = await response.Content.ReadFromJsonAsync<Page<T>>(cancellationToken: ct)
                ?? throw new InvalidDataException("Google Calendar returned no page.");

            if (!string.Equals(page.Kind, kind, StringComparison.Ordinal))
                throw new InvalidDataException("Google Calendar returned an unexpected page type.");

            token = page.NextPageToken;
            if (token is not null && (token.Length == 0 || !tokens.Add(token)))
                throw new InvalidDataException("Google Calendar returned an invalid continuation.");

            yield return page;
        }
        while (token is not null);
    }

    private static ExternalCalendarProviderEvent MapEvent(EventItem item, string? calendarTimeZone)
    {
        var id = Required(item.Id);
        if (item.Status == "cancelled")
            return new(id, item.ICalUid, item.RecurringEventId, string.Empty, default, null,
                false, null, null, "cancelled", null, item.Updated?.UtcDateTime, true);

        var start = item.Start ?? throw new InvalidDataException("Google Calendar returned an event without a start.");
        var end = item.End ?? throw new InvalidDataException("Google Calendar returned an event without an end.");
        var zone = start.TimeZone ?? calendarTimeZone;
        var sensitivity = item.Visibility switch
        {
            "public" or "default" or null => "normal",
            "private" or "confidential" => "private",
            _ => null,
        };
        return new(id, item.ICalUid, item.RecurringEventId,
            string.IsNullOrWhiteSpace(item.Summary) ? "(No title)" : item.Summary,
            ToUtc(start, zone), ToUtc(end, end.TimeZone ?? zone), start.Date is not null,
            item.Location, null, "confirmed", CalendarLink(item.HtmlLink),
            item.Updated?.UtcDateTime, false, zone, sensitivity);
    }

    private static DateTime ToUtc(EventTime time, string? zone)
    {
        if (time.Date is { } date)
        {
            var midnight = DateOnly.ParseExact(date, "yyyy-MM-dd", CultureInfo.InvariantCulture)
                .ToDateTime(TimeOnly.MinValue);
            return TimeZoneInfo.ConvertTimeToUtc(midnight, TimeZoneInfo.FindSystemTimeZoneById(Required(zone)));
        }

        return DateTimeOffset.Parse(Required(time.DateTime), CultureInfo.InvariantCulture,
            DateTimeStyles.None).UtcDateTime;
    }

    private static string? CalendarLink(string? value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && uri.Scheme == "https"
        && uri.Host is "calendar.google.com" or "www.google.com"
            ? value
            : null;

    private static string Required(string? value) =>
        !string.IsNullOrWhiteSpace(value)
            ? value
            : throw new InvalidDataException("Google Calendar returned an incomplete record.");

    private sealed record Page<T>(string? Kind, T[]? Items, string? NextPageToken, string? TimeZone);
    private sealed record CalendarItem(string? Id, string? Summary, string? SummaryOverride,
        bool Primary, string? AccessRole, string? BackgroundColor);
    private sealed record EventTime(string? Date, string? DateTime, string? TimeZone);
    private sealed record EventItem(string? Id, string? ICalUid, string? RecurringEventId, string? Summary,
        EventTime? Start, EventTime? End, string? Status, string? Visibility,
        string? Location, string? HtmlLink, DateTimeOffset? Updated);
}
