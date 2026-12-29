using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class GetMemberExternalCalendarConnections
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/members/{memberId:guid}/external-calendar-connections", async (Guid familyId, Guid memberId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, memberId, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid FamilyId,
        Guid MemberId,
        Guid RequestedByUserId)
        : IQuery<IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>;

    internal sealed class Handler
        : IQueryHandler<Query, IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>>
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

        public async Task<IReadOnlyCollection<ExternalCalendarConnectionSummaryResponse>> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            await CalendarSharingOwnership.EnsureOwnerAsync(_authorizationService, _household,
                query.FamilyId, query.MemberId, query.RequestedByUserId, cancellationToken);

            var memberId = MemberId.From(query.MemberId);
            var familyId = FamilyId.From(query.FamilyId);

            var connections = await _dbContext
                .Set<ExternalCalendarConnection>()
                .AsNoTracking()
                .Include(c => c.Feeds)
                .Where(c => c.MemberId == memberId && c.FamilyId == familyId && c.Status != ExternalCalendarConnectionStatus.Disconnected)
                .OrderBy(c => c.CreatedAtUtc)
                .ToListAsync(cancellationToken);

            var connectionIds = connections.Select(c => c.Id.Value).ToList();
            var importedEntryCounts = connectionIds.Count == 0
                ? new Dictionary<Guid, int>()
                : await _dbContext
                    .Set<ExternalCalendarEntry>()
                    .AsNoTracking()
                    .Where(e => connectionIds.Contains(e.ConnectionId) && !e.IsDeleted)
                    .GroupBy(e => e.ConnectionId)
                    .ToDictionaryAsync(g => g.Key, g => g.Count(), cancellationToken);

            return connections.Select(c => new ExternalCalendarConnectionSummaryResponse(
                c.Id.Value,
                c.MemberId.Value,
                ExternalCalendarProviderNames.ToProviderString(c.Provider),
                ExternalCalendarProviderNames.ToProviderLabel(c.Provider),
                c.AccountEmail,
                c.AccountDisplayLabel,
                c.GetSelectedFeeds().Count,
                c.Horizon.ForwardHorizonDays,
                c.ScheduledRefreshEnabled,
                c.ScheduledRefreshIntervalMinutes,
                c.LastSuccessfulSyncUtc,
                c.LastSyncAttemptUtc,
                c.LastSyncFailureUtc,
                ExternalCalendarConnectionStatusNames.ToStatusString(c.Status),
                c.Status == ExternalCalendarConnectionStatus.Syncing,
                importedEntryCounts.GetValueOrDefault(c.Id.Value, 0),
                c.LastErrorCode,
                c.LastErrorMessage)).ToList().AsReadOnly();
        }
    }
}
