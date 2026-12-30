using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class GetExternalCalendarEntry
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-entries/{entryId:guid}", async (Guid familyId, Guid memberId, Guid entryId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, memberId, entryId, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarEntries)
        .Produces<GetExternalCalendarEntryResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    /// <summary>
    /// Fetches a single persisted external calendar entry by its stored ID.
    /// Authorization is enforced by verifying the entry belongs to a connection owned
    /// by the requested member of the requested family.
    /// </summary>
    internal sealed record Query(
        Guid FamilyId,
        Guid MemberId,
        Guid EntryId,
        Guid RequestedByUserId)
        : IQuery<GetExternalCalendarEntryResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, GetExternalCalendarEntryResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public Handler(
            CalendarDbContext dbContext,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<GetExternalCalendarEntryResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);

            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            if (!await _household.HasMemberAsync(query.FamilyId, query.MemberId, cancellationToken))
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this member agenda is denied.");

            var memberId = MemberId.From(query.MemberId);
            var familyId = FamilyId.From(query.FamilyId);

            // Load the entry, verifying it belongs to a connection owned by the requested member.
            var entry = await _dbContext
                .Set<ExternalCalendarEntry>()
                .AsNoTracking()
                .FirstOrDefaultAsync(e => e.Id == query.EntryId && !e.IsDeleted, cancellationToken);

            if (entry is null)
                throw new CalendarException(CalendarErrorCode.EventNotFound, "External calendar entry not found.");

            // Verify the feed's connection belongs to the requested member.
            var connection = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Include(c => c.Feeds)
                .FirstOrDefaultAsync(c => c.Id == ExternalCalendarConnectionId.From(entry.ConnectionId)
                                       && c.MemberId == memberId
                                       && c.FamilyId == familyId
                                       && c.Status != ExternalCalendarConnectionStatus.Disconnected,
                                       cancellationToken);

            if (connection is null)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Entry does not belong to the requested member.");

            var feed = connection.Feeds.FirstOrDefault(f => f.Id == entry.FeedId && f.IsSelected);
            if (feed is null || !ExternalCalendarDisclosure.IsWithinRecordedWindow(entry, feed))
                throw new CalendarException(CalendarErrorCode.EventNotFound, "External calendar entry not found.");

            if (!ExternalCalendarDisclosure.IsShared(connection, feed) &&
                (await _household.FindMemberByAccountAsync(query.FamilyId, query.RequestedByUserId, cancellationToken))?.Id
                    != connection.MemberId.Value)
                throw new CalendarException(CalendarErrorCode.EventNotFound, "External calendar entry not found.");

            var feedName = feed.CalendarName;
            var providerLabel = ExternalCalendarProviderNames.ToProviderLabel(connection.Provider);

            var zone = (await _household.GetSettingsAsync(query.FamilyId, cancellationToken))?.TimeZoneId;
            var bounds = ExternalCalendarDisclosure.ReaderBounds(entry);
            var times = ExternalEntryTimes.For(bounds.Start, bounds.End, entry.IsAllDay, zone);

            var reducedTitle = ExternalCalendarDisclosure.ReducedTitle(entry, feed);
            var busyOnly = reducedTitle is not null;

            return new GetExternalCalendarEntryResponse(
                entry.Id,
                reducedTitle ?? entry.Title,
                times.Date.ToString("yyyy-MM-dd"),
                times.Time?.ToString("HH:mm"),
                times.EndDate?.ToString("yyyy-MM-dd"),
                times.EndTime?.ToString("HH:mm"),
                entry.IsAllDay,
                busyOnly ? "busy" : entry.Status,
                busyOnly ? null : entry.Location,
                busyOnly ? null : feedName,
                busyOnly ? null : providerLabel,
                busyOnly ? null : entry.OpenInProviderUrl);
        }
    }
}
