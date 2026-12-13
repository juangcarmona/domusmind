using DomusMind.Contracts.Auth;

namespace DomusMind.Infrastructure.Auth;

public static class McpOAuthConstants
{
    public const string CookieScheme = "DomusMind.McpOAuth";
    public const string ReadScope = McpAuthorizationClaims.ReadScope;
    public const string AgendaReadScope = McpAuthorizationClaims.AgendaReadScope;
    public const string WriteScope = McpAuthorizationClaims.WriteScope;
    public const string HouseholdClaim = McpAuthorizationClaims.HouseholdId;
    public const string MemberClaim = McpAuthorizationClaims.MemberId;
    public const string IntegrationNameClaim = McpAuthorizationClaims.IntegrationName;
    public const string ClientIdClaim = "client_id";
}
