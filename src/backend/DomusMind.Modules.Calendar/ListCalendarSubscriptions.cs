using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class ListCalendarSubscriptions
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/calendar/subscriptions", async (Guid familyId, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (user.UserId is not { } userId) return Results.Unauthorized();
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, userId), ct)); }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.CalendarSubscriptions)
        .Produces<IReadOnlyCollection<CalendarSubscriptionSummary>>(StatusCodes.Status200OK);

    internal sealed record Query(Guid FamilyId, Guid RequestedByUserId)
        : IQuery<IReadOnlyCollection<CalendarSubscriptionSummary>>;

    internal sealed class Handler(CalendarDbContext db, IFamilyAuthorizationService authorization)
        : IQueryHandler<Query, IReadOnlyCollection<CalendarSubscriptionSummary>>
    {
        public async Task<IReadOnlyCollection<CalendarSubscriptionSummary>> Handle(Query query,
            CancellationToken cancellationToken)
        {
            if (!await authorization.CanAccessFamilyAsync(query.RequestedByUserId, query.FamilyId, cancellationToken))
                throw new UnauthorizedAccessException("Access to this family is denied.");
            return await db.Set<CalendarSubscription>().AsNoTracking()
                .Where(x => x.FamilyId == query.FamilyId && x.OwnerUserId == query.RequestedByUserId)
                .OrderByDescending(x => x.CreatedAtUtc)
                .Select(x => new CalendarSubscriptionSummary(x.Id.Value, x.Label, x.MemberId,
                    x.CreatedAtUtc, x.ExpiresAtUtc, x.RevokedAtUtc, x.LastAccessedAtUtc, x.AccessCount))
                .ToListAsync(cancellationToken);
        }
    }
}
