using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Calendar;

internal static class GetFamilyPlans
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/events/plans", async (Guid familyId, Guid? memberId, string? from, string? to, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try
            {
                DateOnly? fromDate = from is not null ? DateOnly.ParseExact(from, "yyyy-MM-dd") : null;
                DateOnly? toDate = to is not null ? DateOnly.ParseExact(to, "yyyy-MM-dd") : null;
                return Results.Ok(await queries.Dispatch(new Query(familyId, memberId, fromDate, toDate, user.UserId!.Value), ct));
            }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<FamilyPlansResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(
        Guid FamilyId,
        Guid? MemberId,
        DateOnly? From,
        DateOnly? To,
        Guid RequestedByUserId) : IQuery<FamilyPlansResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, FamilyPlansResponse>
    {
        private readonly CalendarDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IFamilyAuthorizationService _authorizationService;

        public Handler(
            CalendarDbContext dbContext,
            IHouseholdReader household,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _household = household;
            _authorizationService = authorizationService;
        }

        public async Task<FamilyPlansResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);
            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);

            var eventsQuery = _dbContext.Set<CalendarEvent>()
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId);

            if (query.From.HasValue)
                eventsQuery = eventsQuery.Where(e => e.Time.Date >= query.From.Value);
            if (query.To.HasValue)
                eventsQuery = eventsQuery.Where(e => e.Time.Date <= query.To.Value);

            var events = await eventsQuery
                .OrderBy(e => e.Time.Date)
                .ThenBy(e => e.Time.Time)
                .ToListAsync(cancellationToken);

            // Apply optional member filter in-memory (participants stored as JSON)
            if (query.MemberId.HasValue)
            {
                var memberId = MemberId.From(query.MemberId.Value);
                events = events.Where(e => e.ParticipantIds.Contains(memberId)).ToList();
            }

            var householdMembers = await _household.GetMembersAsync(familyId.Value, cancellationToken);
            var memberNameMap = householdMembers?.ToDictionary(m => m.Id, m => m.Name)
                ?? new Dictionary<Guid, string>();

            var plans = events
                .Select(e =>
                {
                    var participants = e.ParticipantIds
                        .Select(p => new ParticipantProjection(
                            p.Value,
                            memberNameMap.GetValueOrDefault(p.Value, "?")))
                        .ToList();
                    var (date, time, endDate, endTime) = CalendarTime.FormatEventTime(e.Time);
                    return new FamilyPlanItem(
                        e.Id.Value,
                        e.Title.Value,
                        date,
                        time,
                        endDate,
                        endTime,
                        e.Status.ToString(),
                        e.Color.Value,
                        e.AreaId?.Value,
                        e.ParticipantIds.Select(p => p.Value).ToList(),
                        participants);
                })
                .ToList();

            return new FamilyPlansResponse(plans);
        }
    }
}
