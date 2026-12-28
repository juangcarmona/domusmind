using DomusMind.Domain.Calendar.ExternalConnections;

namespace DomusMind.Modules.Calendar;

internal static class ExternalCalendarDisclosure
{
    internal static bool IsBusyOnly(ExternalCalendarEntry entry) =>
        string.IsNullOrWhiteSpace(entry.ProviderSensitivity) ||
        string.Equals(entry.ProviderSensitivity, "private", StringComparison.OrdinalIgnoreCase);
}
