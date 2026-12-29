using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Integrations;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

/// <summary>Applies one provider event to the stored external calendar entries of a feed.</summary>
internal static class ExternalCalendarEntryApplier
{
    internal static async Task<(int Imported, int Updated, int Deleted)> ApplyAsync(
        CalendarDbContext db,
        ExternalCalendarConnection connection,
        ExternalCalendarFeed feed,
        ExternalCalendarProviderEvent evt,
        DateTime now,
        CancellationToken cancellationToken)
    {
        var existing = db.Set<ExternalCalendarEntry>().Local
            .FirstOrDefault(e => e.FeedId == feed.Id && e.ExternalEventId == evt.ExternalEventId)
            ?? await db
                .Set<ExternalCalendarEntry>()
                .FirstOrDefaultAsync(e => e.FeedId == feed.Id && e.ExternalEventId == evt.ExternalEventId, cancellationToken);

        if (evt.IsDeleted)
        {
            if (existing is not null && !existing.IsDeleted)
            {
                existing.IsDeleted = true;
                existing.UpdatedAtUtc = now;
                return (0, 0, 1);
            }
            return (0, 0, 0);
        }

        if (existing is null)
        {
            var entry = new ExternalCalendarEntry
            {
                Id = Guid.NewGuid(),
                ConnectionId = connection.Id.Value,
                FeedId = feed.Id,
                Provider = ExternalCalendarProviderNames.ToProviderString(connection.Provider),
                ExternalEventId = evt.ExternalEventId,
                ICalUId = evt.ICalUId,
                SeriesMasterId = evt.SeriesMasterId,
                Title = evt.Title,
                StartsAtUtc = evt.StartsAtUtc,
                EndsAtUtc = evt.EndsAtUtc,
                OriginalTimezone = evt.OriginalTimezone,
                IsAllDay = evt.IsAllDay,
                Location = evt.Location,
                ParticipantSummaryJson = evt.ParticipantSummaryJson,
                Status = evt.Status,
                OpenInProviderUrl = evt.OpenInProviderUrl,
                ProviderModifiedAtUtc = evt.ProviderModifiedAtUtc,
                ProviderSensitivity = evt.Sensitivity,
                IsDeleted = false,
                LastSeenAtUtc = now,
                CreatedAtUtc = now,
                UpdatedAtUtc = now
            };
            db.Set<ExternalCalendarEntry>().Add(entry);
            return (1, 0, 0);
        }

        // Update existing
        existing.Title = evt.Title;
        existing.StartsAtUtc = evt.StartsAtUtc;
        existing.EndsAtUtc = evt.EndsAtUtc;
        existing.OriginalTimezone = evt.OriginalTimezone;
        existing.IsAllDay = evt.IsAllDay;
        existing.Location = evt.Location;
        existing.ParticipantSummaryJson = evt.ParticipantSummaryJson;
        existing.Status = evt.Status;
        existing.OpenInProviderUrl = evt.OpenInProviderUrl;
        existing.ProviderModifiedAtUtc = evt.ProviderModifiedAtUtc;
        existing.ProviderSensitivity = evt.Sensitivity;
        existing.IsDeleted = false;
        existing.LastSeenAtUtc = now;
        existing.UpdatedAtUtc = now;
        return (0, 1, 0);
    }
}
