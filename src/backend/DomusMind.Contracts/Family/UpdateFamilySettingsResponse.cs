namespace DomusMind.Contracts.Family;

public sealed record UpdateFamilySettingsResponse(
    Guid FamilyId,
    string Name,
    string? PrimaryLanguageCode,
    string? FirstDayOfWeek,
    string? DateFormatPreference,
    string? TimeZoneId = null,
    string? IconPng = null,
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null);
