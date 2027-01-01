namespace DomusMind.Modules.Calendar.Contracts;

public sealed record ExternalCalendarFeedResponse(
    string CalendarId,
    string CalendarName,
    bool IsSelected,
    DateTime? LastSuccessfulSyncUtc,
    DateTime? WindowStartUtc,
    DateTime? WindowEndUtc,
    Guid FeedId = default,
    string? DefaultSharingLabel = null,
    bool? ShareWithHousehold = null);
