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

internal static class CreateCalendarSubscription
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/calendar/subscriptions", async (CreateCalendarSubscriptionRequest request, HttpRequest http, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (user.UserId is not { } userId) return Results.Unauthorized();
            try
            {
                var created = await commands.Dispatch(new Command(request.FamilyId, request.Label, request.MemberId, userId), ct);
                var url = $"{http.Scheme}://{http.Host}/calendar/subscriptions/{created.Token}.ics";
                return Results.Created($"/api/calendar/subscriptions/{created.Id}",
                    new CreateCalendarSubscriptionResponse(created.Id, created.Label, created.MemberId, created.ExpiresAtUtc, url));
            }
            catch (UnauthorizedAccessException) { return Results.Forbid(); }
            catch (ArgumentException ex) { return Results.BadRequest(new { error = ex.Message }); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.CalendarSubscriptions)
        .Produces<CreateCalendarSubscriptionResponse>(StatusCodes.Status201Created);

    internal sealed record Command(Guid FamilyId, string Label, Guid? MemberId,
        Guid RequestedByUserId) : ICommand<CreatedCalendarSubscription>;

    internal sealed record CreatedCalendarSubscription(Guid Id, string Label, Guid? MemberId,
        DateTime ExpiresAtUtc, string Token);

    internal sealed class Handler(
        CalendarDbContext db,
        IHouseholdReader household,
        IEventLogWriter eventLog,
        IFamilyAuthorizationService authorization,
        ICalendarSubscriptionTokenGenerator tokens,
        TimeProvider clock)
        : ICommandHandler<Command, CreatedCalendarSubscription>
    {
        public async Task<CreatedCalendarSubscription> Handle(Command command,
            CancellationToken cancellationToken)
        {
            if (!await authorization.CanAccessFamilyAsync(command.RequestedByUserId, command.FamilyId, cancellationToken))
                throw new UnauthorizedAccessException("Access to this family is denied.");
            if (string.IsNullOrWhiteSpace(command.Label) || command.Label.Trim().Length > 100)
                throw new ArgumentException("Label must contain between 1 and 100 characters.");
            if (command.MemberId.HasValue && !await household.HasMemberAsync(command.FamilyId, command.MemberId.Value, cancellationToken))
                throw new ArgumentException("The selected member does not belong to this household.");

            var (token, hash) = tokens.Create();
            var subscription = CalendarSubscription.Create(command.FamilyId, command.RequestedByUserId,
                command.Label, command.MemberId, hash, clock.GetUtcNow().UtcDateTime);
            db.Set<CalendarSubscription>().Add(subscription);
            await eventLog.WriteAsync([subscription], cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            return new(subscription.Id.Value, subscription.Label, subscription.MemberId, subscription.ExpiresAtUtc, token);
        }
    }
}
