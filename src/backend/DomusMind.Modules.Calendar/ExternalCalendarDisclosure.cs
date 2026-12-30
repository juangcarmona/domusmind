using DomusMind.Domain.Calendar.ExternalConnections;

namespace DomusMind.Modules.Calendar;

internal static class ExternalCalendarDisclosure
{
    internal static bool IsShared(ExternalCalendarConnection connection, ExternalCalendarFeed feed) =>
        connection.Provider != ExternalCalendarProvider.Google || feed.ShareWithHousehold == true;

    internal static bool IsWithinRecordedWindow(ExternalCalendarEntry entry, ExternalCalendarFeed feed)
    {
        // Missing window metadata can occur on legacy rows or while a reload is pending.
        // Keep existing entries visible until a successful sync records a new window.
        if (feed.WindowStartUtc is not { } start || feed.WindowEndUtc is not { } end)
            return true;
        if (entry.StartsAtUtc >= end) return false;
        return entry.EndsAtUtc is { } entryEnd && entryEnd > entry.StartsAtUtc
            ? entryEnd > start
            : entry.StartsAtUtc >= start;
    }

    internal static (DateTime Start, DateTime? End) DisplayBounds(ExternalCalendarEntry entry)
    {
        if (!entry.IsAllDay || entry.Provider != ExternalCalendarProviderNames.Google ||
            !TimeZoneInfo.TryFindSystemTimeZoneById(entry.OriginalTimezone ?? "", out var zone))
            return (entry.StartsAtUtc, entry.EndsAtUtc);

        DateTime DateLabel(DateTime instant) => DateOnly.FromDateTime(TimeZoneInfo.ConvertTimeFromUtc(instant, zone))
            .ToDateTime(TimeOnly.MinValue, DateTimeKind.Utc);
        var start = DateLabel(entry.StartsAtUtc);
        // Google end.date is exclusive; the weekly Agenda cell uses an inclusive last day.
        var lastDay = entry.EndsAtUtc is { } end ? DateLabel(end).AddDays(-1) : start;
        return (start, lastDay > start ? lastDay : start);
    }

    internal static string? ReducedTitle(ExternalCalendarEntry entry, ExternalCalendarFeed feed)
    {
        var sensitivity = entry.ProviderSensitivity?.Trim().ToLowerInvariant();
        if (sensitivity is not ("normal" or "personal" or "confidential"))
            return "Busy";

        return entry.SharingOverrideMode switch
        {
            "full" => null,
            "label" => string.IsNullOrWhiteSpace(entry.SharingOverrideLabel) ? "Busy" : entry.SharingOverrideLabel,
            null => feed.DefaultSharingLabel,
            _ => "Busy"
        };
    }
}
