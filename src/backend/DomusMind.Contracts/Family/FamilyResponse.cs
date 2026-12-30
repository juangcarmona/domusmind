namespace DomusMind.Contracts.Family;

public sealed record FamilyResponse(
    Guid FamilyId,
    string Name,
    string? PrimaryLanguageCode,
    DateTime CreatedAtUtc,
    int MemberCount,
    string? FirstDayOfWeek,
    string? DateFormatPreference,
    string? TimeZoneId = null,
    string? IconPng = null,
    string? QuietHoursStart = null,
    string? QuietHoursEnd = null);
