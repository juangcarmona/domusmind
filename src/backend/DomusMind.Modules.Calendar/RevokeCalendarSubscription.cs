using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Calendar;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

internal static class RevokeCalendarSubscription
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapDelete("/api/calendar/subscriptions/{subscriptionId:guid}", async (Guid subscriptionId, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (user.UserId is not { } userId) return Results.Unauthorized();
            return await commands.Dispatch(new Command(subscriptionId, userId), ct) ? Results.NoContent() : Results.NotFound();
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.CalendarSubscriptions);

    internal sealed record Command(Guid SubscriptionId, Guid RequestedByUserId) : ICommand<bool>;

    internal sealed class Handler(CalendarDbContext db, IEventLogWriter eventLog, TimeProvider clock)
        : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken cancellationToken)
        {
            var subscription = await db.Set<CalendarSubscription>().SingleOrDefaultAsync(
                x => x.Id == CalendarSubscriptionId.From(command.SubscriptionId) && x.OwnerUserId == command.RequestedByUserId,
                cancellationToken);
            if (subscription is null) return false;
            subscription.Revoke(clock.GetUtcNow().UtcDateTime);
            await eventLog.WriteAsync([subscription], cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return true;
        }
    }
}
