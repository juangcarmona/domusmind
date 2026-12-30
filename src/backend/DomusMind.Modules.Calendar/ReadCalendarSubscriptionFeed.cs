using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class ReadCalendarSubscriptionFeed
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/calendar/subscriptions/{token}.ics", async (string token, HttpContext http, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (token.Length is < 20 or > 100) return Results.NotFound();
            var feed = await queries.Dispatch(new Query(token), ct);
            if (feed is null) return Results.NotFound();
            http.Response.Headers.CacheControl = "no-store, no-cache";
            http.Response.Headers.Pragma = "no-cache";
            return Results.Content(CalendarSubscriptionIcsFormatter.Format(feed), "text/calendar; charset=utf-8");
        })
        .AllowAnonymous()
        .WithTags(CalendarEndpoints.CalendarSubscriptions)
        .Produces(StatusCodes.Status200OK, contentType: "text/calendar");

    internal sealed record Query(string Token) : IQuery<CalendarSubscriptionFeed?>;

    internal sealed record CalendarSubscriptionFeed(Guid SubscriptionId, string Label,
        IReadOnlyCollection<CalendarSubscriptionFeedPlan> Plans);

    internal sealed record CalendarSubscriptionFeedPlan(Guid PlanId, string Title, DateOnly StartDate,
        TimeOnly? StartTime, DateOnly? EndDate, TimeOnly? EndTime, bool IsCancelled, bool IsAllDay,
        DateTime CreatedAtUtc);

    internal sealed class Handler(CalendarDbContext db, IEventLogWriter eventLog,
        IFamilyAuthorizationService authorization, ICalendarSubscriptionTokenGenerator tokens, TimeProvider clock)
        : IQueryHandler<Query, CalendarSubscriptionFeed?>
    {
        public async Task<CalendarSubscriptionFeed?> Handle(Query query,
            CancellationToken cancellationToken)
        {
            var hash = tokens.Hash(query.Token);
            var subscription = await db.Set<CalendarSubscription>().SingleOrDefaultAsync(
                x => x.TokenHash == hash, cancellationToken);
            var now = clock.GetUtcNow().UtcDateTime;
            if (subscription is null || subscription.RevokedAtUtc.HasValue || now >= subscription.ExpiresAtUtc)
                return null;
            // The link shows what its owner can see, so it gives nothing while they have no access.
            if (!await authorization.CanAccessFamilyAsync(subscription.OwnerUserId, subscription.FamilyId, cancellationToken))
                return null;

            var plans = await db.Set<Domain.Calendar.CalendarEvent>().AsNoTracking()
                .Where(x => x.FamilyId == FamilyId.From(subscription.FamilyId))
                .OrderBy(x => x.Time.Date).ThenBy(x => x.Time.Time)
                .ToListAsync(cancellationToken);
            if (subscription.MemberId.HasValue)
                plans = plans.Where(x => x.ParticipantIds.Any(p => p.Value == subscription.MemberId.Value)).ToList();

            subscription.RecordAccess(now);
            await eventLog.WriteAsync([subscription], cancellationToken);
            await db.SaveChangesAsync(cancellationToken);

            return new(subscription.Id.Value, subscription.Label, plans.Select(x => new CalendarSubscriptionFeedPlan(
                x.Id.Value, x.Title.Value, x.Time.Date, x.Time.Time, x.Time.EndDate, x.Time.EndTime,
                x.Status == EventStatus.Cancelled, x.Time.Time is null, x.CreatedAtUtc)).ToArray());
        }
    }
}
