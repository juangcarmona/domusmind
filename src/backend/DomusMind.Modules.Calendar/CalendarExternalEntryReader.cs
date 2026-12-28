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
        DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken)
    {
        var members = memberIds.Select(MemberId.From).ToList();
        var activeConnections = await db.Set<ExternalCalendarConnection>().AsNoTracking()
            .Include(c => c.Feeds)
            .Where(c => members.Contains(c.MemberId) && c.Status != ExternalCalendarConnectionStatus.Disconnected)
            .ToListAsync(cancellationToken);

        var selectedFeedIds = activeConnections
            .SelectMany(c => c.Feeds.Where(f => f.IsSelected).Select(f => f.Id))
            .ToHashSet();
        if (selectedFeedIds.Count == 0) return [];

        var connectionById = activeConnections.ToDictionary(c => c.Id.Value);
        var startUtc = start.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var endExclusiveUtc = endExclusive.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);

        var entries = await db.Set<ExternalCalendarEntry>().AsNoTracking()
            .Where(e => selectedFeedIds.Contains(e.FeedId) && !e.IsDeleted
                     && e.StartsAtUtc < endExclusiveUtc && (e.EndsAtUtc == null || e.EndsAtUtc >= startUtc))
            .ToListAsync(cancellationToken);

        return entries
            .Where(e => connectionById.ContainsKey(e.ConnectionId))
            .Select(e =>
            {
                var connection = connectionById[e.ConnectionId];
                var busyOnly = ExternalCalendarDisclosure.IsBusyOnly(e);
                return new ExternalCalendarEntryRecord(e.Id, connection.MemberId.Value, busyOnly ? "Busy" : e.Title, e.StartsAtUtc,
                    e.EndsAtUtc, e.IsAllDay, busyOnly ? "busy" : e.Status, busyOnly ? null : e.Location,
                    busyOnly ? null : e.OpenInProviderUrl,
                    busyOnly ? null : connection.Feeds.FirstOrDefault(f => f.Id == e.FeedId)?.CalendarName,
                    busyOnly ? null : ExternalCalendarProviderNames.ToProviderLabel(connection.Provider));
            })
            .ToArray();
    }
}
