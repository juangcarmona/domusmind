namespace DomusMind.Modules.Calendar.Integrations;

/// <summary>
/// The result of an OAuth code exchange for a provider account.
/// </summary>
internal sealed record ExternalCalendarProviderAccount(
    string ProviderAccountId,
    string AccountEmail,
    string? TenantId,
    string EncryptedRefreshToken,
    string GrantedScopes);
