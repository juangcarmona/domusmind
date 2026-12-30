using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Family.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Calendar;

/// <summary>Says when each reminder of a Plan would be sent, before the Plan or the reminder is saved.</summary>
internal static class GetReminderTimes
{
    private const int MostReminders = 20;
    private const int LongestOffset = 366 * 24 * 60;

    /// <summary>Takes the reminders as minutes with a comma between them, for example 60,1440.</summary>
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet("/api/events/reminder-times", async (Guid familyId, string date, string? time, string minutesBefore, ICurrentUser user,
            IQueryDispatcher queries, CancellationToken ct) =>
        {
            try { return Results.Ok(await queries.Dispatch(new Query(familyId, date, time, minutesBefore, user.UserId!.Value), ct)); }
            catch (CalendarException ex) { return CalendarEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(CalendarEndpoints.Events)
        .Produces<ReminderTimesResponse>()
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query(Guid FamilyId, string Date, string? Time, string MinutesBefore, Guid RequestedByUserId)
        : IQuery<ReminderTimesResponse>;

    internal sealed class Handler(IFamilyAuthorizationService authorization, IHouseholdReader household) : IQueryHandler<Query, ReminderTimesResponse>
    {
        public async Task<ReminderTimesResponse> Handle(Query query, CancellationToken cancellationToken)
        {
            if (!await authorization.CanAccessFamilyAsync(query.RequestedByUserId, query.FamilyId, cancellationToken))
                throw new CalendarException(CalendarErrorCode.AccessDenied, "Access to this family is denied.");
            var asked = query.MinutesBefore.Split(',').Select(text => int.TryParse(text, out var minutes) ? minutes : 0).Distinct().ToArray();
            if (asked.Length > MostReminders || asked.Any(minutes => minutes is <= 0 or > LongestOffset))
                throw new CalendarException(CalendarErrorCode.InvalidInput, "A reminder is a positive time before the Plan, of up to one year.");

            Domain.Calendar.ValueObjects.EventTime start;
            try { start = CalendarTime.ParseEventTime(query.Date, query.Time, null, null); }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                throw new CalendarException(CalendarErrorCode.InvalidInput, ex.Message);
            }

            var quiet = (await household.GetSettingsAsync(query.FamilyId, cancellationToken))?.QuietHours ?? QuietHours.Default;
            var starts = ReminderTiming.FallsAt(start.Date, start.Time, 0);
            return new(quiet.Start.ToString("HH:mm"), quiet.End.ToString("HH:mm"), [.. asked.Select(minutes =>
            {
                var falls = ReminderTiming.FallsAt(start.Date, start.Time, minutes);
                return new ReminderTime(minutes, Format(falls), quiet.Contains(TimeOnly.FromDateTime(falls)),
                    Format(ReminderTiming.SentAt(starts, falls, quiet, atItsOwnTime: false)));
            })]);
        }

        private static string Format(DateTime moment) => moment.ToString("yyyy-MM-dd'T'HH:mm");
    }
}
