using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class GetHouseholdCalendarConnectionStatuses
{
    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<IReadOnlyList<HouseholdCalendarConnectionStatusResponse>>;

    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/families/{familyId:guid}/external-calendar-statuses", async
            (Guid familyId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        }).RequireAuthorization().WithTags(CalendarEndpoints.ExternalCalendarConnections)
        .Produces<IReadOnlyList<HouseholdCalendarConnectionStatusResponse>>().Produces(StatusCodes.Status403Forbidden);

    internal sealed class Handler(CalendarDbContext db, IFamilyAuthorizationService authorization,
        IHouseholdReader household) : IQueryHandler<Query, IReadOnlyList<HouseholdCalendarConnectionStatusResponse>>
    {
        public async Task<IReadOnlyList<HouseholdCalendarConnectionStatusResponse>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (!await authorization.CanAccessFamilyAsync(query.UserId, query.FamilyId, cancellationToken))
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Only a household manager can review connection statuses.");
            var actor = await household.FindMemberByAccountAsync(query.FamilyId, query.UserId, cancellationToken);
            if (actor is null || !actor.IsManager || actor.Role != "Adult")
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Only a household manager can review connection statuses.");

            var members = await household.GetMembersAsync(query.FamilyId, cancellationToken)
                ?? throw new CalendarException(CalendarErrorCode.AccessDenied, "The household is unavailable.");
            var memberIds = members.Select(m => m.Id).ToHashSet();
            var familyId = FamilyId.From(query.FamilyId);
            var connections = await db.Set<ExternalCalendarConnection>().AsNoTracking()
                .Where(c => c.FamilyId == familyId && c.Status != ExternalCalendarConnectionStatus.Disconnected)
                .Select(c => new { c.MemberId, c.Status }).ToListAsync(cancellationToken);
            return connections.Where(c => memberIds.Contains(c.MemberId.Value)).Select(c => new HouseholdCalendarConnectionStatusResponse(c.MemberId.Value,
                ExternalCalendarConnectionStatusNames.ToStatusString(c.Status))).ToList();
        }
    }
}
