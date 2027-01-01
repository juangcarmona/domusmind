using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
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

/// <summary>How the core answered a tool call. Only <see cref="LeaseLost"/> stops the run; every other refusal is a plain answer to the model.</summary>
internal enum ToolOutcome
{
    Ok,

    /// <summary>401, 404 or 409: the token, the item, the lease or the request is no longer live.</summary>
    LeaseLost,

    /// <summary>403: the tool is not granted. The core says nothing more, and neither does the host.</summary>
    NotAvailable,

    /// <summary>429: the shared budget of the request is spent.</summary>
    BudgetExhausted,

    /// <summary>422: the call is live but names a part that does not exist (a made-up delegation key). The model is told; the run goes on.</summary>
    NoSuchPart,

    /// <summary>400: the core did not accept the input.</summary>
    Invalid,

    /// <summary>503: the core cannot answer this tool now (for example, knowledge reads are closed).</summary>
    Unavailable,
}

internal sealed record ToolCall<T>(ToolOutcome Outcome, T? Value = default) where T : class;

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

    public Task<LeaseCall> CompleteAsync(string workToken, Guid itemId, string answer, CancellationToken cancellationToken,
        SkillReviewEvidence? review = null, SkillRollbackPoint? rollback = null, ShoppingAddition? shopping = null, ChatPlanOffer? plan = null) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/complete", JsonContent.Create(new CompleteWorkRequest(answer, review, rollback, shopping, plan)), cancellationToken);

    public Task<LeaseCall> FailAsync(string workToken, Guid itemId, string code, bool retryable, CancellationToken cancellationToken) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/fail", JsonContent.Create(new FailWorkRequest(code, retryable)), cancellationToken);

    public Task<LeaseCall> WriteOperatorNoticeAsync(string workToken, Guid itemId, OperatorNoticeRequest notice, CancellationToken cancellationToken) =>
        SendAsync(workToken, $"api/agent/work/{itemId}/operator-notices", JsonContent.Create(notice), cancellationToken);

    public Task<ToolCall<ProposedSkillResponse>> ProposeSkillAsync(
        string workToken, Guid itemId, string skill, ProposeSkillVersionRequest proposal, CancellationToken cancellationToken) =>
        ToolAsync<ProposedSkillResponse>(HttpMethod.Post, $"api/agent/work/{itemId}/skills/{Uri.EscapeDataString(skill)}/proposals",
            workToken, JsonContent.Create(proposal), cancellationToken);

    public Task<ToolCall<KnowledgeSearchToolResponse>> SearchKnowledgeAsync(string workToken, string query, CancellationToken cancellationToken) =>
        ToolAsync<KnowledgeSearchToolResponse>(
            HttpMethod.Post, "api/agent/knowledge/search", workToken, JsonContent.Create(new KnowledgeSearchToolRequest(query, null)), cancellationToken);

    public Task<ToolCall<NodeDiagnosisResponse>> ReadNodeAsync(string workToken, CancellationToken cancellationToken) =>
        ToolAsync<NodeDiagnosisResponse>(HttpMethod.Post, "api/agent/operation/diagnosis", workToken, null, cancellationToken);

    public Task<ToolCall<IsolatedNodeDiagnosisResponse>> RequestIsolatedDiagnosisAsync(string workToken, CancellationToken cancellationToken) =>
        ToolAsync<IsolatedNodeDiagnosisResponse>(HttpMethod.Post, "api/agent/operation/isolated-diagnosis", workToken, null, cancellationToken);

    public Task<ToolCall<RepositoryPreparationProgress>> RequestRepositoryPreparationAsync(string workToken, CancellationToken ct) =>
        ToolAsync<RepositoryPreparationProgress>(HttpMethod.Post, "api/agent/operation/repository-preparation", workToken, null, ct);

    public Task<ToolCall<RepositoryApplicationProgress>> RequestRepositoryApplicationAsync(string workToken, CancellationToken ct) =>
        ToolAsync<RepositoryApplicationProgress>(HttpMethod.Post, "api/agent/operation/repository-application", workToken, null, ct);

    public Task<ToolCall<TelegramToolResponse>> InvokeTelegramToolAsync(string token, Guid item,
        string tool, object arguments, CancellationToken ct) =>
        ToolAsync<TelegramToolResponse>(HttpMethod.Post, $"api/agent/work/{item}/telegram-tools", token,
            JsonContent.Create(new TelegramToolCall(tool, JsonSerializer.SerializeToElement(arguments, JsonSerializerOptions.Web))), ct);

    public Task<ToolCall<GmailSearchResponse>> SearchGmailAsync(string token, Guid item,
        GmailSearchRequest input, CancellationToken ct) =>
        ToolAsync<GmailSearchResponse>(HttpMethod.Post, $"api/agent/work/{item:D}/gmail/search", token,
            JsonContent.Create(input), ct);

    public Task<ToolCall<GmailThreadEvidence>> ReadGmailThreadAsync(string token, Guid item,
        GmailReadRequest input, CancellationToken ct) =>
        ToolAsync<GmailThreadEvidence>(HttpMethod.Post, $"api/agent/work/{item:D}/gmail/thread", token,
            JsonContent.Create(input), ct);

    public Task<ToolCall<RecallRememberedFactsResponse>> RecallRememberedFactsAsync(string workToken, string query, CancellationToken ct) =>
        ToolAsync<RecallRememberedFactsResponse>(HttpMethod.Post, "api/agent/knowledge/remembered-facts",
            workToken, JsonContent.Create(new RecallRememberedFactsRequest(query)), ct);

    public Task<ToolCall<ShoppingReadToolResponse>> ReadShoppingAsync(string workToken, CancellationToken cancellationToken) =>
        ToolAsync<ShoppingReadToolResponse>(
            HttpMethod.Get, "api/agent/shopping/read", workToken, null, cancellationToken);

    public Task<ToolCall<AgendaReadToolResponse>> ReadAgendaAsync(string workToken, string day, CancellationToken cancellationToken, bool mine = false) =>
        ToolAsync<AgendaReadToolResponse>(
            HttpMethod.Get, $"api/agent/agenda/read?day={Uri.EscapeDataString(day)}{(mine ? "&mine=true" : "")}", workToken, null, cancellationToken);

    public Task<ToolCall<HomeClassificationToolResponse>> ProposeHomeClassificationAsync(string workToken, HomeClassificationToolRequest input, CancellationToken cancellationToken) =>
        ToolAsync<HomeClassificationToolResponse>(
            HttpMethod.Post, "api/agent/home/classification", workToken, JsonContent.Create(input), cancellationToken);

    public Task<ToolCall<HomeSetupToolResponse>> InspectHomeSetupAsync(string workToken, HomeSetupToolRequest input, CancellationToken cancellationToken) =>
        ToolAsync<HomeSetupToolResponse>(
            HttpMethod.Post, "api/agent/home/setup", workToken, JsonContent.Create(input), cancellationToken);

    public Task<ToolCall<HomeEntitiesToolResponse>> ListHomeEntitiesAsync(string workToken, HomeEntitiesToolRequest input, CancellationToken cancellationToken) =>
        ToolAsync<HomeEntitiesToolResponse>(
            HttpMethod.Post, "api/agent/home/entities", workToken, JsonContent.Create(input), cancellationToken);

    public Task<ToolCall<HomeReferenceToolResponse>> RecallHomeReferenceAsync(string workToken, CancellationToken cancellationToken) =>
        ToolAsync<HomeReferenceToolResponse>(HttpMethod.Get, "api/agent/knowledge/home-reference", workToken, null, cancellationToken);

    public Task<ToolCall<HomeReferenceToolResponse>> RememberHomeReferenceAsync(string workToken, CancellationToken cancellationToken) =>
        ToolAsync<HomeReferenceToolResponse>(HttpMethod.Post, "api/agent/knowledge/home-reference", workToken, null, cancellationToken);

    public Task<ToolCall<HomeReadToolResponse>> ReadHomeAsync(string workToken, HomeReadToolRequest input, CancellationToken cancellationToken) =>
        ToolAsync<HomeReadToolResponse>(
            HttpMethod.Post, "api/agent/home/read", workToken, JsonContent.Create(input), cancellationToken);

    public Task<ToolCall<HomeActionToolResponse>> OfferHomeActionAsync(string workToken, HomeActionToolRequest input, CancellationToken cancellationToken) =>
        ToolAsync<HomeActionToolResponse>(
            HttpMethod.Post, "api/agent/home/offer", workToken, JsonContent.Create(input), cancellationToken);

    public Task<ToolCall<DelegatedWorkResponse>> DelegateAsync(string workToken, Guid itemId, DelegateWorkRequest body, CancellationToken cancellationToken) =>
        ToolAsync<DelegatedWorkResponse>(HttpMethod.Post, $"api/agent/work/{itemId}/delegate", workToken, JsonContent.Create(body), cancellationToken);

    public Task<ToolCall<ChildResultResponse>> ReadChildResultAsync(string workToken, Guid itemId, string key, CancellationToken cancellationToken) =>
        ToolAsync<ChildResultResponse>(HttpMethod.Get, $"api/agent/work/{itemId}/delegations/{Uri.EscapeDataString(key)}", workToken, null, cancellationToken);

    public async Task<bool> IsSkillAutoActivationAllowedAsync(string workToken, Guid itemId, CancellationToken cancellationToken)
    {
        try
        {
            var result = await ToolAsync<SkillAutoActivationPermission>(HttpMethod.Get,
                $"api/agent/work/{itemId}/skills/auto-activation", workToken, null, cancellationToken);
            return result is { Outcome: ToolOutcome.Ok, Value.Allowed: true };
        }
        catch (Exception ex) when (ex is HttpRequestException or JsonException)
        {
            return false;
        }
    }

    private async Task<ToolCall<T>> ToolAsync<T>(HttpMethod method, string path, string workToken, HttpContent? content, CancellationToken cancellationToken)
        where T : class
    {
        using var request = Authorized(method, path, workToken);
        request.Content = content;
        using var response = await Http.SendAsync(request, cancellationToken);
        switch (response.StatusCode)
        {
            case HttpStatusCode.Conflict or HttpStatusCode.Unauthorized or HttpStatusCode.NotFound:
                return new ToolCall<T>(ToolOutcome.LeaseLost);
            case HttpStatusCode.Forbidden:
                return new ToolCall<T>(ToolOutcome.NotAvailable);
            case HttpStatusCode.TooManyRequests:
                return new ToolCall<T>(ToolOutcome.BudgetExhausted);
            case HttpStatusCode.UnprocessableEntity:
                return new ToolCall<T>(ToolOutcome.NoSuchPart);
            case HttpStatusCode.BadRequest:
                return new ToolCall<T>(ToolOutcome.Invalid);
            case HttpStatusCode.ServiceUnavailable:
                return new ToolCall<T>(ToolOutcome.Unavailable);
        }

        response.EnsureSuccessStatusCode();
        return new ToolCall<T>(ToolOutcome.Ok, await response.Content.ReadFromJsonAsync<T>(cancellationToken));
    }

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
