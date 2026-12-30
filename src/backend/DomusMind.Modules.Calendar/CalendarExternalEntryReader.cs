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
        DateOnly start, DateOnly endExclusive, CancellationToken cancellationToken, Guid? privateOwner = null)
    {
        var members = memberIds.Select(MemberId.From).ToList();
        var activeConnections = await db.Set<ExternalCalendarConnection>().AsNoTracking()
            .Include(c => c.Feeds)
            .Where(c => members.Contains(c.MemberId) && c.Status != ExternalCalendarConnectionStatus.Disconnected)
            .ToListAsync(cancellationToken);

        var selectedFeedIds = activeConnections
            .SelectMany(c => c.Feeds.Where(f => f.IsSelected && (ExternalCalendarDisclosure.IsShared(c, f) || c.MemberId.Value == privateOwner)).Select(f => f.Id))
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
            .Where(e => connectionById.TryGetValue(e.ConnectionId, out var c) &&
                c.Feeds.Any(f => f.Id == e.FeedId && f.IsSelected && ExternalCalendarDisclosure.IsWithinRecordedWindow(e, f)))
            .Select(e =>
            {
                var connection = connectionById[e.ConnectionId];
                var feed = connection.Feeds.First(f => f.Id == e.FeedId && f.IsSelected);
                var reducedTitle = ExternalCalendarDisclosure.ReducedTitle(e, feed);
                var busyOnly = reducedTitle is not null;
                return new ExternalCalendarEntryRecord(e.Id, connection.MemberId.Value, reducedTitle ?? e.Title, e.StartsAtUtc,
                    e.EndsAtUtc, e.IsAllDay, busyOnly ? "busy" : e.Status, busyOnly ? null : e.Location,
                    busyOnly ? null : e.OpenInProviderUrl,
                    busyOnly ? null : feed.CalendarName,
                    busyOnly ? null : ExternalCalendarProviderNames.ToProviderLabel(connection.Provider));
            })
            .ToArray();
    }

    public async Task<IReadOnlyList<Guid>> GetMembersWithStoppedCalendarsAsync(IReadOnlyCollection<Guid> memberIds, CancellationToken cancellationToken)
    {
        var members = memberIds.Select(MemberId.From).ToList();
        ExternalCalendarConnectionStatus[] stopped = [ExternalCalendarConnectionStatus.NeedsAttention, ExternalCalendarConnectionStatus.PartialFailure,
            ExternalCalendarConnectionStatus.Failed, ExternalCalendarConnectionStatus.AuthExpired];
        return (await db.Set<ExternalCalendarConnection>().AsNoTracking()
                .Where(connection => members.Contains(connection.MemberId) && stopped.Contains(connection.Status) &&
                    (connection.Provider != ExternalCalendarProvider.Google ||
                     connection.Feeds.Any(feed => feed.IsSelected && feed.ShareWithHousehold == true)))
                .Select(connection => connection.MemberId).Distinct().ToListAsync(cancellationToken))
            .Select(member => member.Value).ToArray();
    }
}
