namespace DomusMind.Modules.Calendar.Contracts;

public sealed record ConfigureExternalCalendarConnectionRequest(
    IReadOnlyCollection<ExternalCalendarSelectionRequest> SelectedCalendars,
    int ForwardHorizonDays,
    bool ScheduledRefreshEnabled,
    int ScheduledRefreshIntervalMinutes);
