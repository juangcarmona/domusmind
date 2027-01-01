using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Tasks;

internal static class GetRoutineReminderTime
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/routines/reminder-time", async (Guid familyId, TimeOnly? start, int? minutesBefore,
            TimeOnly? at, ICurrentUser user, IQueryDispatcher queries, CancellationToken ct, bool previousDay = false) =>
        {
            if (!user.IsAuthenticated || user.UserId is null) return Results.Unauthorized();
            try
            {
                return Results.Ok(await queries.Dispatch(new Query(familyId, user.UserId.Value, start,
                    new(minutesBefore, at, previousDay)), ct));
            }
            catch (TasksException ex) { return TasksEndpointErrors.Result(ex); }
        }).Produces<Preview>().RequireAuthorization().WithTags("Routines");

    internal sealed record Query(Guid FamilyId, Guid UserId, TimeOnly? Start, RoutineReminder Reminder) : IQuery<Preview>;
    internal sealed record Preview(bool InQuietHours, string FallsAt, string SentAt, int DaysBefore, bool CanChooseOwnTime);

    internal sealed class Handler(IFamilyAuthorizationService authorization, IHouseholdReader household) : IQueryHandler<Query, Preview>
    {
        public async Task<Preview> Handle(Query query, CancellationToken cancellationToken)
        {
            if (!await authorization.CanAccessFamilyAsync(query.UserId, query.FamilyId, cancellationToken))
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");
            try { RoutineSchedule.Daily(query.Start).WithReminder(query.Reminder); }
            catch (InvalidOperationException ex) { throw new TasksException(TasksErrorCode.InvalidInput, ex.Message); }

            var person = await household.FindMemberByAccountAsync(query.FamilyId, query.UserId, cancellationToken);
            var quiet = (await household.GetSettingsAsync(query.FamilyId, cancellationToken))?.QuietHours ?? QuietHours.Default;
            // A representative occurrence, independent of the recurrence and the browser's time zone.
            var date = new DateOnly(5000, 1, 1);
            var (falls, sent) = RoutineReminderTiming.Calculate(date, query.Start, query.Reminder, quiet);
            return new(quiet.Contains(TimeOnly.FromDateTime(falls)), falls.ToString("HH:mm"), sent.ToString("HH:mm"),
                date.DayNumber - DateOnly.FromDateTime(sent).DayNumber,
                person?.Role == "Adult");
        }
    }
}
