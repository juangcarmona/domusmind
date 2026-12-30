namespace DomusMind.Domain.Calendar.ExternalConnections;

public enum ExternalCalendarProvider
{
    Microsoft,
    Google
}

public static class ExternalCalendarProviderNames
{
    public const string Microsoft = "microsoft";
    public const string Google = "google";

    public static string ToProviderString(ExternalCalendarProvider provider) => provider switch
    {
        ExternalCalendarProvider.Microsoft => Microsoft,
        ExternalCalendarProvider.Google => Google,
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };

    public static string ToProviderLabel(ExternalCalendarProvider provider) => provider switch
    {
        ExternalCalendarProvider.Microsoft => "Outlook",
        ExternalCalendarProvider.Google => "Google Calendar",
        _ => throw new ArgumentOutOfRangeException(nameof(provider))
    };
}
