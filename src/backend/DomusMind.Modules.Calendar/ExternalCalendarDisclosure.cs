using DomusMind.Domain.Calendar.ExternalConnections;

namespace DomusMind.Modules.Calendar;

internal static class ExternalCalendarDisclosure
{
    internal static string? ReducedTitle(ExternalCalendarEntry entry, ExternalCalendarFeed feed)
    {
        if (string.IsNullOrWhiteSpace(entry.ProviderSensitivity) ||
            string.Equals(entry.ProviderSensitivity.Trim(), "private", StringComparison.OrdinalIgnoreCase))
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
