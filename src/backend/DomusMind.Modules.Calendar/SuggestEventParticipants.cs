using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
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

internal static class SuggestEventParticipants
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/events/{id:guid}/suggest-participants", async (Guid id, Guid familyId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, id, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<SuggestEventParticipantsResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status404NotFound);

    internal sealed record Query(
        Guid FamilyId,
        Guid EventId,
        Guid RequestedByUserId) : IQuery<SuggestEventParticipantsResponse>;

    internal sealed class Handler
        : IQueryHandler<Query, SuggestEventParticipantsResponse>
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

        public async Task<SuggestEventParticipantsResponse> Handle(
            Query query,
            CancellationToken cancellationToken)
        {
            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                query.RequestedByUserId, query.FamilyId, cancellationToken);
            if (!canAccess)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");

            var familyId = FamilyId.From(query.FamilyId);

            var targetEvent = await _dbContext.Set<CalendarEvent>()
                .AsNoTracking()
                .SingleOrDefaultAsync(
                    e => e.Id == CalendarEventId.From(query.EventId) && e.FamilyId == familyId,
                    cancellationToken);

            if (targetEvent is null)
                throw new CalendarException(CalendarErrorCode.EventNotFound, "Event not found.");

            var members = await _household.GetMembersAsync(familyId.Value, cancellationToken);

            if (members is null)
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Family not found.");

            var currentParticipants = targetEvent.ParticipantIds.Select(p => p.Value).ToHashSet();
            var candidates = members.Where(m => !currentParticipants.Contains(m.Id)).ToList();

            // Count participation frequency across all family calendar events
            var allEvents = await _dbContext.Set<CalendarEvent>()
                .AsNoTracking()
                .Where(e => e.FamilyId == familyId)
                .ToListAsync(cancellationToken);

            var participationCounts = candidates.ToDictionary(
                m => m.Id,
                m => allEvents.Count(e => e.ParticipantIds.Any(p => p.Value == m.Id)));

            var suggestions = candidates
                .OrderByDescending(m => participationCounts[m.Id])
                .Select(m => new ParticipantSuggestion(m.Id, m.Name, participationCounts[m.Id]))
                .ToList();

            return new SuggestEventParticipantsResponse(query.EventId, suggestions);
        }
    }
}
