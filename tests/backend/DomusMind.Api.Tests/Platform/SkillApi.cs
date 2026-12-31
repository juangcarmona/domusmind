using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Agents.Contracts;

namespace DomusMind.Api.Tests.Platform;

/// <summary>Steps shared by the skill endpoint tests: an Owl claim that may propose, the skill work it queues and the notices the host writes.</summary>
internal static class SkillApi
{
    public const string OwlText = "# Owl\n\nAnswer briefly and use short sentences.\n";

    public static string Hex(char c) => new(c, 64);

    /// <summary>The operator asks Owl to improve its skill. Only this work holds the proposal tool.</summary>
    public static async Task<ClaimWorkResponse> ClaimOwlAsync(AgentApiHost host)
    {
        (await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", AgentApiHost.Operator,
            new { text = "Explain results in shorter sentences.", agent = "owl", skillImprovement = true }))).EnsureSuccessStatusCode();
        return (await host.ClaimAsync())!;
    }

    public static HttpRequestMessage Propose(AgentApiHost host, ClaimWorkResponse claim, string skill, object? body = null) =>
        host.WithBearer(HttpMethod.Post, $"/api/agent/work/{claim.Item.Id}/skills/{skill}/proposals", claim.WorkToken,
            body ?? new ProposeSkillVersionRequest(SkillFormatNames.Markdown, OwlText, "Shorter sentences"));

    /// <summary>Owl proposes and the host claims the resulting skill work item.</summary>
    public static async Task<ClaimWorkResponse> ProposeAndClaimAsync(AgentApiHost host, string? content = null)
    {
        var owl = await ClaimOwlAsync(host);
        var response = await host.Client.SendAsync(Propose(host, owl, "owl",
            new ProposeSkillVersionRequest(SkillFormatNames.Markdown, content ?? OwlText, "Shorter sentences")));
        response.EnsureSuccessStatusCode();
        return (await host.ClaimAsync())!;
    }

    public static HttpRequestMessage WriteNotice(AgentApiHost host, ClaimWorkResponse skillClaim, OperatorNoticeRequest notice) =>
        host.WithBearer(HttpMethod.Post, $"/api/agent/work/{skillClaim.Item.Id}/operator-notices", skillClaim.WorkToken, notice);

    /// <summary>Writes a waiting notice for a made-up version, as the host does after verification, and returns its identifiers.</summary>
    public static async Task<(Guid VersionId, string Digest)> WaitingAsync(AgentApiHost host, string reach = "Small", params string[] reasons)
    {
        var skillClaim = await ProposeAndClaimAsync(host);
        var versionId = Guid.NewGuid();
        var digest = Hex('c');
        var response = await host.Client.SendAsync(WriteNotice(host, skillClaim, new OperatorNoticeRequest(OperatorNoticeKinds.SkillWaiting, versionId, digest, reach, reasons)));
        response.EnsureSuccessStatusCode();
        return (versionId, digest);
    }

    public static HttpRequestMessage Decide(AgentApiHost host, Guid user, Guid versionId, string digest, string decision) =>
        host.AsMember(HttpMethod.Post, $"/api/platform/skill-versions/{versionId}/decision", user, new { digest, decision });

    public static Dictionary<string, string?> ReviewedVerifierSettings() => new()
    {
        ["Platform:Skills:AutoActivation:OwnerUserId"] = AgentApiHost.Operator.ToString(),
        ["Platform:Skills:AutoActivation:ReviewedEvidenceDigest"] = Hex('e'),
    };

    public static HttpRequestMessage SetSwitch(AgentApiHost host, Guid user, bool enabled) =>
        host.AsMember(HttpMethod.Put, "/api/platform/skill-activation", user, new { enabled });

    public static JsonElement InputOf(ClaimWorkResponse claim)
    {
        using var json = JsonDocument.Parse(claim.Item.Input);
        return json.RootElement.Clone();
    }
}
