using DomusMind.Modules.Calendar.Contracts;

namespace DomusMind.Mcp.Tools;

internal static class SelectedAgendaTimeProjection
{
    internal static IReadOnlyCollection<SelectedAgendaEventOutput> ProjectWindow(
        IEnumerable<MemberAgendaItem> items, DateOnly from, DateOnly to, TimeZoneInfo householdZone)
    {
        var civilStart = from.ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var civilEnd = to.AddDays(1).ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var instantStart = HouseholdDayBoundary.Start(from, householdZone);
        var instantEnd = HouseholdDayBoundary.Start(to.AddDays(1), householdZone);
        if (instantStart >= instantEnd || DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instantStart, householdZone)) != from)
            throw new InvalidDataException("Household calendar date is unavailable.");

        // The legacy query can return older native point events. Exclude them
        // before conversion so an unrelated historical DST ambiguity cannot fail this read.
        return items.Where(item => item.Type is "event" or "external-calendar-entry")
            .Where(item => item.Type != "event" || item.AllDay || Overlaps(item.StartsAtUtc, item.EndsAtUtc, civilStart, civilEnd))
            .Select(item => Project(item, householdZone))
            .Where(item => item.AllDay
                ? Overlaps(item.StartsAtUtc, item.EndsAtUtc, civilStart, civilEnd)
                : Overlaps(item.StartsAtUtc, item.EndsAtUtc, instantStart, instantEnd))
            .ToArray();
    }

    private static bool Overlaps(DateTime start, DateTime? end, DateTime windowStart, DateTime windowEnd) =>
        start < windowEnd && (end.HasValue && end.Value > start ? end.Value > windowStart : start >= windowStart);

    internal static SelectedAgendaEventOutput Project(MemberAgendaItem item, TimeZoneInfo householdZone)
    {
        // Native EventTime is a civil date/time despite the legacy DTO's UTC
        // label. Normalize this delegated projection without changing other readers.
        var start = item.StartsAtUtc;
        var end = item.EndsAtUtc;
        // Native day ranges include their final calendar date; the delegated
        // contract and imported provider dates use an exclusive end instead.
        if (item.Type == "event" && item.AllDay && end.HasValue)
            end = end.Value.AddDays(1);
        if (item.Type == "event" && !item.AllDay)
        {
            start = HouseholdInstant(start, householdZone);
            end = end.HasValue ? HouseholdInstant(end.Value, householdZone) : null;
        }
        else if (item.Type == "external-calendar-entry" && item.AllDay)
        {
            // Provider all-day boundaries are stored as instants. Recover their
            // calendar labels in the recorded source zone; never shift the date
            // through the server/connector zone or guess a missing source zone.
            var sourceTimezone = item.InternalOriginalTimezone ?? item.OriginalTimezone;
            if (sourceTimezone is null ||
                !TimeZoneInfo.TryFindSystemTimeZoneById(sourceTimezone, out var sourceZone))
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

    private static DateTime HouseholdInstant(DateTime value, TimeZoneInfo householdZone)
    {
        var local = DateTime.SpecifyKind(value, DateTimeKind.Unspecified);
        if (householdZone.IsInvalidTime(local) || householdZone.IsAmbiguousTime(local))
            throw new InvalidDataException("Civil time has no unambiguous household instant.");
        return TimeZoneInfo.ConvertTimeToUtc(local, householdZone);
    }
}
