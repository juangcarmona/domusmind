using DomusMind.Contracts.Calendar;

namespace DomusMind.Mcp.Tools;

internal static class SelectedAgendaTimeProjection
{
    internal static SelectedAgendaEventOutput Project(MemberAgendaItem item, TimeZoneInfo householdZone)
    {
        // Native EventTime is a civil date/time despite the legacy DTO's UTC
        // label. Normalize this delegated projection without changing other readers.
        DateTime NativeInstant(DateTime value)
        {
            var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
            if (householdZone.IsInvalidTime(local) || householdZone.IsAmbiguousTime(local))
                throw new InvalidDataException("Native event time has no unambiguous household instant.");
            return TimeZoneInfo.ConvertTimeToUtc(local, householdZone);
        }

        var start = item.StartsAtUtc;
        var end = item.EndsAtUtc;
        if (item.Type == "event" && !item.AllDay)
        {
            start = NativeInstant(start);
            end = end.HasValue ? NativeInstant(end.Value) : null;
        }
        else if (item.Type == "external-calendar-entry" && item.AllDay)
        {
            // Provider all-day boundaries are stored as instants. Recover their
            // calendar labels in the recorded source zone; never shift the date
            // through the server/connector zone or guess a missing source zone.
            if (item.OriginalTimezone is null ||
                !TimeZoneInfo.TryFindSystemTimeZoneById(item.OriginalTimezone, out var sourceZone))
                throw new InvalidDataException("Imported all-day source timezone is unavailable.");
            DateTime CalendarLabel(DateTime instant) =>
                DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(
                    DateTime.SpecifyKind(instant, DateTimeKind.Utc), sourceZone))
                    .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
            start = CalendarLabel(start);
            end = end.HasValue ? CalendarLabel(end.Value) : null;
        }
        return new SelectedAgendaEventOutput(item.Title, start, end, item.AllDay, item.Status);
    }
}
