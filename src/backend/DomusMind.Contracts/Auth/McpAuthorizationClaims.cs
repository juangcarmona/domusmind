namespace DomusMind.Contracts.Auth;

/// <summary>Stable OAuth scopes and claims carried by DomusMind MCP access tokens.</summary>
public static class McpAuthorizationClaims
{
    public const string ReadScope = "mcp.read";
    public const string AgendaReadScope = "mcp.agenda.read";
    public const string WriteScope = "mcp.write";
    public const string HouseholdId = "dm_household_id";
    public const string MemberId = "dm_member_id";
    public const string IntegrationName = "dm_integration_name";
    public const string GrantExpiresAtUtc = "dm_grant_expires_at_utc";
}
