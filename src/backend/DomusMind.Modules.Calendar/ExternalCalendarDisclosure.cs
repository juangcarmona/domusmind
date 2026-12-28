using DomusMind.Domain.Calendar.ExternalConnections;

namespace DomusMind.Modules.Calendar;

internal static class ExternalCalendarDisclosure
{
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
