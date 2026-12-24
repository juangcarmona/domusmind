using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using DomusMind.Agents.Contracts;
using Microsoft.Extensions.Options;

namespace DomusMind.Agents.Host.Core;

/// <summary>What a call about a claimed item told the host.</summary>
internal enum LeaseCall
{
    Accepted,

    /// <summary>The core refused the token or the generation: the claim is no longer ours.</summary>
    Lost,
}

/// <summary>The host's only outbound dependency (ADR-0022): the core's agent API. It never calls a model directly.</summary>
internal sealed class CoreClient(IHttpClientFactory factory, IOptions<CoreConnectionOptions> core, IOptions<AgentsHostOptions> host)
{
    public const string HttpClientName = "core";

    private HttpClient Http => factory.CreateClient(HttpClientName);

    public async Task<string> GetClientTokenAsync(CancellationToken cancellationToken)
    {
        var response = await Http.PostAsJsonAsync(
            "api/agent/token", new AgentTokenRequest(core.Value.ClientId, core.Value.ClientSecret), cancellationToken);
        response.EnsureSuccessStatusCode();
        return (await response.Content.ReadFromJsonAsync<AgentTokenResponse>(cancellationToken))!.AccessToken;
    }

    /// <summary>Long-polls for work. Returns null when the wait ended with no item.</summary>
    public async Task<ClaimWorkResponse?> ClaimAsync(string clientToken, CancellationToken cancellationToken)
    {
        using var request = Authorized(HttpMethod.Post, $"api/agent/work/claim?wait={(int)host.Value.ClaimWait.TotalSeconds}", clientToken);
        request.Content = JsonContent.Create(new ClaimWorkRequest(host.Value.HostId));
        using var response = await Http.SendAsync(request, cancellationToken);
        if (response.StatusCode == HttpStatusCode.NoContent) return null;
        response.EnsureSuccessStatusCode();
        return await response.Content.ReadFromJsonAsync<ClaimWorkResponse>(cancellationToken);
    }

    public Task<LeaseCall> HeartbeatAsync(string workToken, Guid itemId, CancellationToken cancellationToken) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/heartbeat", content: null, cancellationToken);

    public Task<LeaseCall> CompleteAsync(string workToken, Guid itemId, string answer, AnsweredBy? answeredBy, CancellationToken cancellationToken) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/complete", JsonContent.Create(new CompleteWorkRequest(answer, answeredBy)), cancellationToken);

    public Task<LeaseCall> FailAsync(string workToken, Guid itemId, string code, bool retryable, CancellationToken cancellationToken) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/fail", JsonContent.Create(new FailWorkRequest(code, retryable)), cancellationToken);

    private async Task<LeaseCall> SendAsync(string workToken, string path, HttpContent? content, CancellationToken cancellationToken)
    {
        using var request = Authorized(HttpMethod.Post, path, workToken);
        request.Content = content;
        using var response = await Http.SendAsync(request, cancellationToken);
        if (response.StatusCode is HttpStatusCode.Conflict or HttpStatusCode.Unauthorized or HttpStatusCode.Forbidden or HttpStatusCode.NotFound)
            return LeaseCall.Lost;
        response.EnsureSuccessStatusCode();
        return LeaseCall.Accepted;
    }

    private static HttpRequestMessage Authorized(HttpMethod method, string path, string token)
    {
        var request = new HttpRequestMessage(method, path);
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return request;
    }
}
