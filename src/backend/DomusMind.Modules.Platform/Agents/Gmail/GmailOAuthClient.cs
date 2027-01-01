using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed class GmailOAuthClient(HttpClient client, IOptions<GmailOAuthOptions> options)
{
    internal const string ReadScope = "https://www.googleapis.com/auth/gmail.readonly";
    private const string EmailScope = "https://www.googleapis.com/auth/userinfo.email";

    internal string AuthorizationUrl(string callback, string state, string challenge) =>
        QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth",
            new Dictionary<string, string?>
            {
                ["client_id"] = options.Value.ClientId,
                ["redirect_uri"] = callback,
                ["response_type"] = "code",
                ["scope"] = $"openid {EmailScope} {ReadScope}",
                ["access_type"] = "offline",
                ["prompt"] = "consent select_account",
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256",
                ["state"] = state,
            });

    internal async Task<GmailOAuthGrant?> ExchangeAsync(string code, string callback, string verifier, CancellationToken ct)
    {
        var tokens = await PostTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = callback,
            ["code_verifier"] = verifier,
        }, ct);
        if (tokens is null || string.IsNullOrWhiteSpace(tokens.RefreshToken) || !ReadOnly(tokens.Scope))
            return null;

        using var request = new HttpRequestMessage(HttpMethod.Get, "https://openidconnect.googleapis.com/v1/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        using var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var identity = await response.Content.ReadFromJsonAsync<Identity>(cancellationToken: ct);
        if (identity is not { EmailVerified: true } || string.IsNullOrWhiteSpace(identity.Sub) ||
            identity.Sub.Length > 200 || string.IsNullOrWhiteSpace(identity.Email) || identity.Email.Length > 256)
            return null;

        return new GmailOAuthGrant(identity.Sub, identity.Email, tokens.RefreshToken);
    }

    internal async Task<string?> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        if (!options.Value.IsConfigured)
            return null;

        var tokens = await PostTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
        }, ct);

        return tokens?.Scope is { } scope && !ReadOnly(scope) ? null : tokens?.AccessToken;
    }

    private async Task<Tokens?> PostTokensAsync(Dictionary<string, string> values, CancellationToken ct)
    {
        values["client_id"] = options.Value.ClientId!;
        values["client_secret"] = options.Value.ClientSecret!;
        using var form = new FormUrlEncodedContent(values);
        using var response = await client.PostAsync("https://oauth2.googleapis.com/token", form, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest &&
            (await response.Content.ReadFromJsonAsync<TokenError>(cancellationToken: ct))?.Error == "invalid_grant")
            return null;
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<Tokens>(cancellationToken: ct);
        return tokens is not null && !string.IsNullOrWhiteSpace(tokens.AccessToken)
            && string.Equals(tokens.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase) ? tokens : null;
    }

    private static bool ReadOnly(string? scope)
    {
        var granted = scope?.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        return granted is not null && granted.Contains(ReadScope, StringComparer.Ordinal)
            && granted.All(value => value is ReadScope or EmailScope or "openid" or "email");
    }

    private sealed record Tokens(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("token_type")] string? TokenType, string? Scope);

    private sealed record TokenError(string? Error);
    private sealed record Identity(string? Sub, string? Email,
        [property: JsonPropertyName("email_verified")] bool EmailVerified);
}

internal sealed record GmailOAuthGrant(string Subject, string Email, string RefreshToken);
