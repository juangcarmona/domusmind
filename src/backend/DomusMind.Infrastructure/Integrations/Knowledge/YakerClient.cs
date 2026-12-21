using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Knowledge;

internal sealed class YakerClient(IHttpClientFactory clients, YakerTokenProvider tokens,
    IOptions<YakerOptions> options) : IYakerClient
{
    internal const string HttpClientName = "YakerApi";

    public async Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Put, SourcePath(sourceKey),
            await tokens.GetPublisherTokenAsync(cancellationToken), JsonContent.Create(publication), cancellationToken);
        return await ReadAsync<YakerOperation>(response, cancellationToken);
    }

    public async Task<YakerOperation> GetOperationAsync(Guid operationId,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Get, $"operations/{operationId:D}",
            await tokens.GetPublisherTokenAsync(cancellationToken), null, cancellationToken);
        return await ReadAsync<YakerOperation>(response, cancellationToken);
    }

    public async Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit,
        CancellationToken cancellationToken = default)
    {
        var wireMode = mode switch
        {
            YakerSearchMode.Text => "text",
            YakerSearchMode.Semantic => "semantic",
            _ => throw new ArgumentOutOfRangeException(nameof(mode)),
        };
        using var response = await SendAsync(HttpMethod.Post, "search",
            await tokens.GetReaderTokenAsync(cancellationToken),
            JsonContent.Create(new { query, mode = wireMode, limit }), cancellationToken);
        return (await ReadAsync<SearchResponse>(response, cancellationToken)).Results
            ?? throw new InvalidDataException("Yaker returned no search result list.");
    }

    public async Task WithdrawAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken = default)
    {
        var path = $"{SourcePath(sourceKey)}?expectedRevision={Uri.EscapeDataString(expectedRevision)}";
        using var response = await SendAsync(HttpMethod.Delete, path,
            await tokens.GetPublisherTokenAsync(cancellationToken), null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    private static string SourcePath(string sourceKey) => $"sources/{Uri.EscapeDataString(sourceKey)}";

    private async Task<HttpResponseMessage> SendAsync(HttpMethod method, string path, string token,
        HttpContent? content, CancellationToken cancellationToken)
    {
        var endpoint = new Uri(new Uri(options.Value.BaseUrl),
            $"v1/domains/{Uri.EscapeDataString(options.Value.Domain)}/{path}");
        using var client = clients.CreateClient(HttpClientName);
        using var request = new HttpRequestMessage(method, endpoint) { Content = content };
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return await client.SendAsync(request, cancellationToken);
    }

    private static async Task<T> ReadAsync<T>(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        await EnsureSuccessAsync(response, cancellationToken);
        return await response.Content.ReadFromJsonAsync<T>(cancellationToken)
            ?? throw new InvalidDataException("Yaker returned an empty response.");
    }

    private static async Task EnsureSuccessAsync(HttpResponseMessage response, CancellationToken cancellationToken)
    {
        if (response.IsSuccessStatusCode)
            return;

        ErrorResponse? body = null;
        try
        {
            body = await response.Content.ReadFromJsonAsync<ErrorResponse>(cancellationToken);
        }
        catch (JsonException)
        {
            // A proxy can return a non-JSON error. Don't expose the response body.
        }
        catch (NotSupportedException)
        {
        }
        throw new YakerRequestException(response.StatusCode, body?.Error?.Code, body?.Error?.Retryable ?? false);
    }

    private sealed record SearchResponse(IReadOnlyList<YakerPassage>? Results);
    private sealed record ErrorResponse(YakerFailure? Error);
}
