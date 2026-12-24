using System.Security.Cryptography;
using System.Text;
using System.Text.Json.Nodes;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents;

internal static class AgentTokenTypes
{
    /// <summary>Proves the client credentials. Accepted only to claim work.</summary>
    public const string Client = "client";

    /// <summary>Names one item and one lease generation. Accepted only for calls about that item.</summary>
    public const string Work = "work";
}

/// <summary>What a validated token says. The core still re-reads the item before it acts on <see cref="ItemId"/> and <see cref="Generation"/>.</summary>
internal sealed record AgentTokenClaims(string Type, string ClientId, WorkItemId? ItemId, int? Generation);

/// <summary>
/// Issues and checks the two short-lived tokens of the agent API: a client token from the credential exchange and a
/// work token from a claim. A token is <c>payload.signature</c>, both base64url, signed with HMAC-SHA256. It grants
/// nothing by itself: every call re-reads the item (ADR-0022 decision 3).
/// </summary>
internal sealed class AgentTokens(IOptions<AgentHostOptions> options, TimeProvider clock)
{
    private AgentHostOptions Settings => options.Value;

    public bool IsConfigured => Settings.IsConfigured;
    public TimeSpan Lifetime => Settings.TokenLifetime;

    /// <summary>Compares the supplied credentials with the configured ones without leaking their length or prefix through timing.</summary>
    public bool CredentialsMatch(string clientId, string clientSecret) =>
        IsConfigured
        & Same(clientId, Settings.ClientId)
        & Same(clientSecret, Settings.ClientSecret);

    public string IssueClient(string clientId) => Issue(AgentTokenTypes.Client, clientId, null, null);

    public string IssueWork(string clientId, WorkItemId item, int generation) => Issue(AgentTokenTypes.Work, clientId, item, generation);

    /// <summary>Returns the claims of a token that is well formed, correctly signed and not expired; otherwise null.</summary>
    public AgentTokenClaims? Validate(string token)
    {
        if (!IsConfigured) return null;
        var parts = token.Split('.');
        if (parts.Length != 2) return null;
        try
        {
            var payload = WebEncoders.Base64UrlDecode(parts[0]);
            var signature = WebEncoders.Base64UrlDecode(parts[1]);
            if (!CryptographicOperations.FixedTimeEquals(Sign(payload), signature)) return null;
            var node = JsonNode.Parse(payload)!.AsObject();
            if (node["exp"]!.GetValue<long>() <= clock.GetUtcNow().ToUnixTimeSeconds()) return null;
            var type = node["typ"]!.GetValue<string>();
            var client = node["sub"]!.GetValue<string>();
            if (!Same(client, Settings.ClientId)) return null;
            if (type == AgentTokenTypes.Client) return new AgentTokenClaims(type, client, null, null);
            if (type != AgentTokenTypes.Work) return null;
            return new AgentTokenClaims(type, client, new WorkItemId(Guid.Parse(node["item"]!.GetValue<string>())), node["gen"]!.GetValue<int>());
        }
        catch (Exception ex) when (ex is FormatException or System.Text.Json.JsonException or InvalidOperationException or NullReferenceException)
        {
            return null;
        }
    }

    private string Issue(string type, string clientId, WorkItemId? item, int? generation)
    {
        var node = new JsonObject
        {
            ["typ"] = type,
            ["sub"] = clientId,
            ["exp"] = (clock.GetUtcNow() + Settings.TokenLifetime).ToUnixTimeSeconds(),
        };
        if (item is { } id) node["item"] = id.Value.ToString("D");
        if (generation is { } gen) node["gen"] = gen;
        var payload = Encoding.UTF8.GetBytes(node.ToJsonString());
        return $"{WebEncoders.Base64UrlEncode(payload)}.{WebEncoders.Base64UrlEncode(Sign(payload))}";
    }

    private byte[] Sign(byte[] payload) => HMACSHA256.HashData(Encoding.UTF8.GetBytes(Settings.WorkTokenKey), payload);

    private static bool Same(string supplied, string expected) =>
        CryptographicOperations.FixedTimeEquals(SHA256.HashData(Encoding.UTF8.GetBytes(supplied)), SHA256.HashData(Encoding.UTF8.GetBytes(expected)));
}
