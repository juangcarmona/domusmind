using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Integrations.Knowledge;

internal sealed class YakerTokenProvider(
    IHttpClientFactory clients, IOptions<YakerOptions> options, TimeProvider clock)
{
    internal const string HttpClientName = "YakerIdentity";
    private readonly TokenCache _publisher = new();
    private readonly TokenCache _reader = new();

    public Task<string> GetPublisherTokenAsync(CancellationToken cancellationToken) =>
        GetTokenAsync(_publisher, options.Value.Publisher, cancellationToken);

    public Task<string> GetReaderTokenAsync(CancellationToken cancellationToken) =>
        GetTokenAsync(_reader, options.Value.Reader, cancellationToken);

    private async Task<string> GetTokenAsync(TokenCache cache, YakerClientCredentials credentials,
        CancellationToken cancellationToken)
    {
        await cache.Gate.WaitAsync(cancellationToken);
        try
        {
            if (cache.Token is not null && cache.RefreshAt > clock.GetUtcNow())
                return cache.Token;

            using var client = clients.CreateClient(HttpClientName);
            using var body = new FormUrlEncodedContent(new Dictionary<string, string>
            {
                ["grant_type"] = "client_credentials",
                ["client_id"] = credentials.ClientId,
                ["client_secret"] = credentials.ClientSecret,
            });
            using var response = await client.PostAsync(options.Value.TokenEndpoint, body, cancellationToken);
            if (!response.IsSuccessStatusCode)
                throw new HttpRequestException("Yaker identity provider could not issue a service token.", null, response.StatusCode);

            var token = await response.Content.ReadFromJsonAsync<TokenResponse>(cancellationToken);
            if (token is null || string.IsNullOrWhiteSpace(token.AccessToken) || token.ExpiresIn <= 0)
                throw new InvalidDataException("Yaker identity provider returned an invalid token response.");

            cache.Token = token.AccessToken;
            cache.RefreshAt = clock.GetUtcNow().AddSeconds(Math.Max(0, token.ExpiresIn - 30));
            return token.AccessToken;
        }
        finally
        {
            cache.Gate.Release();
        }
    }

    private sealed class TokenCache
    {
        public SemaphoreSlim Gate { get; } = new(1, 1);
        public string? Token { get; set; }
        public DateTimeOffset RefreshAt { get; set; }
    }

    private sealed record TokenResponse(
        [property: JsonPropertyName("access_token")] string AccessToken,
        [property: JsonPropertyName("expires_in")] int ExpiresIn);
}
