using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

// BR-CALENDAR-EXTERNAL-ENTRIES-OWNER-SCOPE-ONLY. Titles leave the database only for the member who asks about their own day.
internal static class TelegramPersonalCalendars
{
    public const string Kind = "Calendario personal";
    private static readonly TimeSpan Outdated = TimeSpan.FromHours(24);

    internal static async Task<TelegramPersonalCalendarRead> ReadAsync(IDomusMindDbContext db, FamilyId family,
        IReadOnlyList<Guid> people, Guid? titlesFor, DateOnly from, DateOnly to, TimeZoneInfo zone, DateTime nowUtc,
        int limit, CancellationToken ct)
    {
        var members = people.Select(MemberId.From).ToArray();
        var connections = (await db.Set<ExternalCalendarConnection>().AsNoTracking().Include(item => item.Feeds)
            .Where(item => item.FamilyId == family && members.Contains(item.MemberId)
                && item.Status != ExternalCalendarConnectionStatus.Disconnected).ToListAsync(ct))
            .Where(item => item.Feeds.Any(feed => feed.IsSelected)).ToArray();
        if (connections.Length == 0) return new([], [], false, false);

        // Stored in UTC. One extra day on each side covers every zone before the exact local check.
        var fromUtc = DateTime.SpecifyKind(from.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddDays(-1);
        var untilUtc = DateTime.SpecifyKind(to.ToDateTime(TimeOnly.MinValue), DateTimeKind.Utc).AddDays(2);
        var feeds = connections.SelectMany(item => item.Feeds).Where(feed => feed.IsSelected).Select(feed => feed.Id).ToArray();
        var titled = connections.Where(item => item.MemberId.Value == titlesFor).Select(item => item.Id.Value).ToArray();
        var entries = await db.Set<ExternalCalendarEntry>().AsNoTracking().Where(item => feeds.Contains(item.FeedId)
                && !item.IsDeleted && item.Status != "cancelled" && item.StartsAtUtc < untilUtc
                && (item.EndsAtUtc ?? item.StartsAtUtc) >= fromUtc)
            .OrderBy(item => item.StartsAtUtc).ThenBy(item => item.Id).Take(limit + 1)
            .Select(item => new { item.Id, item.ConnectionId, item.StartsAtUtc, item.EndsAtUtc, item.IsAllDay,
                Title = titled.Contains(item.ConnectionId) ? item.Title : null }).ToListAsync(ct);

        var owners = connections.ToDictionary(item => item.Id.Value, item => item.MemberId.Value);
        var rows = new List<TelegramReadRow>();
        foreach (var entry in entries.Take(limit))
        {
            // Outlook stores an all-day entry as midnight to midnight without a zone.
            var start = entry.IsAllDay ? entry.StartsAtUtc : Local(entry.StartsAtUtc, zone);
            var end = entry.EndsAtUtc is not { } until ? start : entry.IsAllDay ? until : Local(until, zone);
            var firstDay = DateOnly.FromDateTime(start);
            // An entry that ends at midnight does not reach the next day.
            var lastDay = DateOnly.FromDateTime(end > start ? end.AddTicks(-1) : end);
            if (firstDay > to || lastDay < from) continue;
            rows.Add(new(entry.Id, Kind, entry.Title ?? "Ocupado", firstDay, entry.IsAllDay ? null : TimeOnly.FromDateTime(start),
                lastDay, entry.IsAllDay || end <= start ? null
                    // Several days ending at midnight end on the evening before.
                    : lastDay > firstDay && end.TimeOfDay == TimeSpan.Zero ? new TimeOnly(23, 59) : TimeOnly.FromDateTime(end), People: [owners[entry.ConnectionId]]));
        }
        var unread = connections.Where(item => !Covers(item, from, to, zone, nowUtc)).Select(item => item.MemberId.Value).Distinct().ToArray();
        return new(rows, unread, true, entries.Count > limit);
    }

    private static bool Covers(ExternalCalendarConnection connection, DateOnly from, DateOnly to, TimeZoneInfo zone, DateTime nowUtc)
    {
        if (connection.Status is not (ExternalCalendarConnectionStatus.Healthy or ExternalCalendarConnectionStatus.Syncing
            or ExternalCalendarConnectionStatus.Rehydrating) || connection.LastSuccessfulSyncUtc is not { } synced
            || nowUtc - synced > Outdated) return false;
        return connection.Feeds.Where(feed => feed.IsSelected).All(feed => feed.WindowStartUtc is { } start && feed.WindowEndUtc is { } end
            && DateOnly.FromDateTime(Local(start, zone)) <= from && DateOnly.FromDateTime(Local(end, zone)) >= to);
    }

    private static DateTime Local(DateTime utc, TimeZoneInfo zone) =>
        TimeZoneInfo.ConvertTimeFromUtc(DateTime.SpecifyKind(utc, DateTimeKind.Utc), zone);
}

internal sealed record TelegramPersonalCalendarRead(IReadOnlyList<TelegramReadRow> Rows, IReadOnlyList<Guid> UnreadPeople,
    bool HasCalendars, bool Truncated);
