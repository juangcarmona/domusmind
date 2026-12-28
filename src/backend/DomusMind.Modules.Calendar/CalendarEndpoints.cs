using DomusMind.Modules.Calendar.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Calendar;

internal static class CalendarEndpoints
{
    internal const string Events = "Events";
    internal const string MemberAgenda = "MemberAgenda";
    internal const string CalendarSubscriptions = "CalendarSubscriptions";
    internal const string ExternalCalendarConnections = "ExternalCalendarConnections";
    internal const string ExternalCalendarEntries = "ExternalCalendarEntries";

    internal static IResult Error(CalendarException error) => Results.Json(new { error = error.Message }, statusCode: error.Code switch
    {
        CalendarErrorCode.EventNotFound => 404,
        CalendarErrorCode.ParticipantNotFound => 404,
        CalendarErrorCode.ReminderOffsetNotFound => 404,
        CalendarErrorCode.ConnectionNotFound => 404,
        CalendarErrorCode.AccessDenied => 403,
        CalendarErrorCode.EventAlreadyCancelled => 409,
        CalendarErrorCode.DuplicateParticipant => 409,
        CalendarErrorCode.DuplicateReminderOffset => 409,
        CalendarErrorCode.ConnectionAlreadyExists => 409,
        CalendarErrorCode.ConnectionSyncInProgress => 409,
        CalendarErrorCode.ConnectionAuthExpired => 422,
        CalendarErrorCode.InvalidInput => 400,
        CalendarErrorCode.ProviderAuthFailed => 400,
        CalendarErrorCode.ProviderApiError => 502,
        CalendarErrorCode.ProviderNotConfigured => 503,
        _ => 500,
    });
}
