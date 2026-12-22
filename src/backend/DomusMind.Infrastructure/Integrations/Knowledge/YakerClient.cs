using System.Net;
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
    private const int MaxScopePairs = 256;
    private const int MaxSearchBytes = 65_536;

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
        return await SearchAtAsync("search", JsonContent.Create(new { query, mode = WireMode(mode), limit }),
            cancellationToken);
    }

    public async Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode,
        int limit, IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken cancellationToken = default)
    {
        ArgumentNullException.ThrowIfNull(sourceRevisions);
        if (sourceRevisions.Count > MaxScopePairs)
            throw new YakerRequestException(HttpStatusCode.UnprocessableEntity, "invalid_source_scope", false);

        var body = JsonSerializer.SerializeToUtf8Bytes(new { query, mode = WireMode(mode), limit, sourceRevisions },
            JsonSerializerOptions.Web);
        if (body.Length > MaxSearchBytes)
            throw new YakerRequestException(HttpStatusCode.RequestEntityTooLarge, "source_too_large", false);

        var content = new ByteArrayContent(body);
        content.Headers.ContentType = new MediaTypeHeaderValue("application/json") { CharSet = "utf-8" };
        return await SearchAtAsync("search/restricted", content, cancellationToken);
    }

    private async Task<IReadOnlyList<YakerPassage>> SearchAtAsync(string path, HttpContent content,
        CancellationToken cancellationToken)
    {
        using (content)
        using (var response = await SendAsync(HttpMethod.Post, path,
            await tokens.GetReaderTokenAsync(cancellationToken), content, cancellationToken))
        {
            return (await ReadAsync<SearchResponse>(response, cancellationToken)).Results
                ?? throw new InvalidDataException("Yaker returned no search result list.");
        }
    }

    private static string WireMode(YakerSearchMode mode) => mode switch
    {
        YakerSearchMode.Text => "text",
        YakerSearchMode.Semantic => "semantic",
        _ => throw new ArgumentOutOfRangeException(nameof(mode)),
    };

    public async Task WithdrawAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendWithdrawalAsync(sourceKey, expectedRevision, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
    }

    public async Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken = default)
    {
        using var response = await SendWithdrawalAsync(sourceKey, expectedRevision, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return response.StatusCode == HttpStatusCode.NoContent &&
            response.Headers.TryGetValues("Yaker-Withdrawal-Semantics", out var semantics) &&
            semantics.SequenceEqual(["revision-retirement-v1"], StringComparer.Ordinal);
    }

    public async Task<YakerSourceRetirement> RetireSourceAsync(string sourceKey, CancellationToken cancellationToken = default)
    {
        using var response = await SendAsync(HttpMethod.Put, $"retired-sources/{Uri.EscapeDataString(sourceKey)}",
            await tokens.GetPublisherTokenAsync(cancellationToken), null, cancellationToken);
        await EnsureSuccessAsync(response, cancellationToken);
        return new(response.StatusCode == HttpStatusCode.NoContent &&
            response.Headers.TryGetValues("Yaker-Withdrawal-Semantics", out var semantics) &&
            semantics.SequenceEqual(["source-retirement-v1"], StringComparer.Ordinal));
    }

    private async Task<HttpResponseMessage> SendWithdrawalAsync(string sourceKey, string expectedRevision,
        CancellationToken cancellationToken)
    {
        var path = $"{SourcePath(sourceKey)}?expectedRevision={Uri.EscapeDataString(expectedRevision)}";
        return await SendAsync(HttpMethod.Delete, path, await tokens.GetPublisherTokenAsync(cancellationToken),
            null, cancellationToken);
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
        throw new YakerRequestException(response.StatusCode, body?.Error?.Code, body?.Error?.Retryable ?? false,
            body?.Error?.RequestId);
    }

    private sealed record SearchResponse(IReadOnlyList<YakerPassage>? Results);
    private sealed record ErrorResponse(ErrorDetail? Error);
    private sealed record ErrorDetail(string? Code, bool Retryable, string? RequestId);
}
