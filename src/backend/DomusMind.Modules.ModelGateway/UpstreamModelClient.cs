using System.Net.Http.Headers;
using System.Text;
using System.Text.Json.Nodes;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

/// <summary>How an upstream call ended. Only an answered call carries a body.</summary>
internal enum UpstreamOutcome
{
    Answered,
    Refused,
    TimedOut,
}

internal sealed record UpstreamResult(UpstreamOutcome Outcome, int? StatusCode = null, string? Body = null, int? PromptTokens = null, int? CompletionTokens = null);

/// <summary>
/// One non-streaming chat completion call to a configured endpoint. The wait is bounded by <see cref="ModelGatewayOptions.UpstreamTimeout"/>
/// and there is no retry. The call carries the endpoint's own key, never the work token.
/// </summary>
internal sealed class UpstreamModelClient(IHttpClientFactory clients, IOptions<ModelGatewayOptions> options)
{
    public const string ClientName = "model-gateway-upstream";

    public Task<UpstreamResult> CompleteAsync(ModelEndpointOptions endpoint, JsonObject request, CancellationToken cancellationToken) =>
        PostAsync(endpoint, "/chat/completions", request, cancellationToken);

    /// <summary>One embeddings call to the same kind of endpoint, bound and keyed in the same way.</summary>
    public Task<UpstreamResult> EmbedAsync(ModelEndpointOptions endpoint, JsonObject request, CancellationToken cancellationToken) =>
        PostAsync(endpoint, "/embeddings", request, cancellationToken);

    private async Task<UpstreamResult> PostAsync(ModelEndpointOptions endpoint, string path, JsonObject request, CancellationToken cancellationToken)
    {
        using var bound = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        bound.CancelAfter(options.Value.UpstreamTimeout);
        try
        {
            using var message = new HttpRequestMessage(HttpMethod.Post, endpoint.BaseUrl.TrimEnd('/') + path)
            {
                Content = new StringContent(request.ToJsonString(), Encoding.UTF8, "application/json"),
            };
            if (!string.IsNullOrEmpty(endpoint.ApiKey)) message.Headers.Authorization = new AuthenticationHeaderValue("Bearer", endpoint.ApiKey);

            using var response = await clients.CreateClient(ClientName).SendAsync(message, bound.Token);
            var status = (int)response.StatusCode;
            if (!response.IsSuccessStatusCode) return new UpstreamResult(UpstreamOutcome.Refused, status);

            var body = await response.Content.ReadAsStringAsync(bound.Token);
            return Parse(status, body);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            return new UpstreamResult(UpstreamOutcome.TimedOut);
        }
        catch (HttpRequestException)
        {
            return new UpstreamResult(UpstreamOutcome.Refused);
        }
    }

    private static UpstreamResult Parse(int status, string body)
    {
        try
        {
            var usage = JsonNode.Parse(body)?["usage"];
            return new UpstreamResult(UpstreamOutcome.Answered, status, body, Count(usage, "prompt_tokens"), Count(usage, "completion_tokens"));
        }
        catch (System.Text.Json.JsonException)
        {
            return new UpstreamResult(UpstreamOutcome.Refused, status);
        }
    }

    private static int? Count(JsonNode? usage, string name) =>
        usage?[name] is JsonValue value && value.TryGetValue<int>(out var count) ? count : null;
}
