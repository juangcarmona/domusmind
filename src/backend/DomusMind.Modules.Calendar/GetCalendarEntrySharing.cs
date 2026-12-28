using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class GetCalendarEntrySharing
{
    internal sealed record Query(Guid FamilyId, Guid MemberId, Guid EntryId, Guid RequestedByUserId)
        : IQuery<CalendarEntrySharingResponse>;

    internal sealed class Handler(CalendarDbContext db, IFamilyAuthorizationService authorization, IHouseholdReader household)
        : IQueryHandler<Query, CalendarEntrySharingResponse>
    {
        public async Task<CalendarEntrySharingResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            await CalendarSharingOwnership.EnsureOwnerAsync(authorization, household, query.FamilyId, query.MemberId,
                query.RequestedByUserId, cancellationToken);
            var entry = await db.Set<ExternalCalendarEntry>().AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == query.EntryId && !e.IsDeleted, cancellationToken)
                ?? throw new CalendarException(CalendarErrorCode.EventNotFound, "Calendar entry not found.");
            var connection = await CalendarSharingOwnership.GetAsync(db, authorization, household, query.FamilyId,
                query.MemberId, entry.ConnectionId, query.RequestedByUserId, cancellationToken);
            if (!connection.Feeds.Any(f => f.Id == entry.FeedId))
                throw new CalendarException(CalendarErrorCode.EventNotFound, "Calendar entry not found.");
            return new CalendarEntrySharingResponse(connection.Id.Value, entry.SharingOverrideMode ?? "inherit", entry.SharingOverrideLabel);
        }
    }
}
