using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

/// <summary>Imported external entries of selected feeds, read for the household weekly grid.</summary>
internal sealed class CalendarExternalEntryReader(CalendarDbContext db) : ICalendarExternalEntryReader
{
    public async Task<IReadOnlyList<ExternalCalendarEntryRecord>> GetEntriesAsync(IReadOnlyCollection<Guid> memberIds,
        DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken, Guid? privateOwner = null,
        bool includeGoogleCalendarEntries = true)
    {
        var members = memberIds.Select(MemberId.From).ToList();
        var activeConnections = await db.Set<ExternalCalendarConnection>().AsNoTracking()
            .Include(c => c.Feeds)
            .Where(c => members.Contains(c.MemberId) && c.Status != ExternalCalendarConnectionStatus.Disconnected &&
                (includeGoogleCalendarEntries || c.Provider != ExternalCalendarProvider.Google))
            .ToListAsync(cancellationToken);

        var selectedFeedIds = activeConnections
            .SelectMany(c => c.Feeds.Where(f => Visible(c, f, privateOwner)).Select(f => f.Id))
            .ToHashSet();
        if (selectedFeedIds.Count == 0) return [];

        var connectionById = activeConnections.ToDictionary(c => c.Id.Value);
        var startUtc = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endExclusiveUtc = endExclusive.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        // A provider day can start or end on an adjacent UTC date.
        var googleAllDayStart = startUtc > DateTime.MinValue.AddDays(1) ? startUtc.AddDays(-1) : DateTime.MinValue;
        var googleAllDayEnd = endExclusiveUtc < DateTime.MaxValue.AddDays(-1) ? endExclusiveUtc.AddDays(1) : DateTime.MaxValue;
        var entries = await db.Set<ExternalCalendarEntry>().AsNoTracking()
            .Where(e => selectedFeedIds.Contains(e.FeedId) && !e.IsDeleted
                     && ((e.StartsAtUtc < endExclusiveUtc && (e.EndsAtUtc == null || e.EndsAtUtc >= startUtc)) ||
                         (e.Provider == ExternalCalendarProviderNames.Google && e.IsAllDay &&
                          e.StartsAtUtc < googleAllDayEnd && (e.EndsAtUtc == null || e.EndsAtUtc >= googleAllDayStart))))
            .ToListAsync(cancellationToken);

        return entries
            .Where(e => connectionById.TryGetValue(e.ConnectionId, out var c) &&
                c.Feeds.Any(f => f.Id == e.FeedId && f.IsSelected && ExternalCalendarDisclosure.IsWithinRecordedWindow(e, f)))
            .Select(e =>
            {
                var connection = connectionById[e.ConnectionId];
                var feed = connection.Feeds.First(f => f.Id == e.FeedId && f.IsSelected);
                var reducedTitle = ExternalCalendarDisclosure.ReducedTitle(e, feed);
                var busyOnly = reducedTitle is not null;
                var bounds = ExternalCalendarDisclosure.ReaderBounds(e);
                return new ExternalCalendarEntryRecord(e.Id, connection.MemberId.Value, reducedTitle ?? e.Title, bounds.Start,
                    bounds.End, e.IsAllDay, busyOnly ? "busy" : e.Status, busyOnly ? null : e.Location,
                    busyOnly ? null : e.OpenInProviderUrl,
                    busyOnly ? null : feed.CalendarName,
                    busyOnly ? null : ExternalCalendarProviderNames.ToProviderLabel(connection.Provider));
            })
            .Where(entry => entry.StartsAtUtc < endExclusiveUtc &&
                (entry.EndsAtUtc is { } end && end > entry.StartsAtUtc ? end > startUtc : entry.StartsAtUtc >= startUtc))
            .ToArray();
    }

    public async Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> memberIds,
        CancellationToken cancellationToken, bool includeGoogleCalendarEntries = true, Guid? privateOwner = null)
    {
        var members = memberIds.Select(MemberId.From).ToList();
        ExternalCalendarConnectionStatus[] stopped = [ExternalCalendarConnectionStatus.NeedsAttention, ExternalCalendarConnectionStatus.PartialFailure,
            ExternalCalendarConnectionStatus.Failed, ExternalCalendarConnectionStatus.AuthExpired];
        var connections = await db.Set<ExternalCalendarConnection>().AsNoTracking()
            .Include(connection => connection.Feeds)
            .Where(connection => members.Contains(connection.MemberId) && stopped.Contains(connection.Status) &&
                (includeGoogleCalendarEntries || connection.Provider != ExternalCalendarProvider.Google))
            .ToListAsync(cancellationToken);
        return connections
            .Where(connection => connection.Feeds.Any(feed => Visible(connection, feed, privateOwner)))
            .Select(connection => connection.MemberId.Value).Distinct().ToArray();
    }

    private static bool Visible(ExternalCalendarConnection connection, ExternalCalendarFeed feed, Guid? privateOwner) =>
        feed.IsSelected && (connection.MemberId.Value == privateOwner || ExternalCalendarDisclosure.IsShared(connection, feed));
}
