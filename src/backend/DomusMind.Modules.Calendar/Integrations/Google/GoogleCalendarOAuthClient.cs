using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json.Serialization;
using DomusMind.Modules.Calendar.Contracts;
using Microsoft.AspNetCore.WebUtilities;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.Calendar.Integrations.Google;

internal sealed class GoogleCalendarOAuthClient(HttpClient client, IOptions<GoogleCalendarOptions> options)
{
    internal const string CalendarListScope = "https://www.googleapis.com/auth/calendar.calendarlist.readonly";
    internal const string CalendarEventsScope = "https://www.googleapis.com/auth/calendar.events.readonly";
    private const string EmailScope = "https://www.googleapis.com/auth/userinfo.email";

    internal string AuthorizationUrl(string callback, string state, string challenge) =>
        QueryHelpers.AddQueryString("https://accounts.google.com/o/oauth2/v2/auth",
            new Dictionary<string, string?>
            {
                ["client_id"] = options.Value.ClientId,
                ["redirect_uri"] = callback,
                ["response_type"] = "code",
                ["scope"] = $"openid {EmailScope} {CalendarListScope} {CalendarEventsScope}",
                ["access_type"] = "offline",
                ["prompt"] = "consent select_account",
                ["code_challenge"] = challenge,
                ["code_challenge_method"] = "S256",
                ["state"] = state,
            });

    internal async Task<GoogleCalendarGrant> ExchangeAsync(
        string code, string callback, string verifier, CancellationToken ct)
    {
        var tokens = await PostTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "authorization_code",
            ["code"] = code,
            ["redirect_uri"] = callback,
            ["code_verifier"] = verifier,
        }, ct);

        if (tokens is null || string.IsNullOrWhiteSpace(tokens.RefreshToken) ||
            !HasReadOnlyCalendarGrant(tokens.Scope))
            throw Failed("Google did not grant continued read access to calendars.");

        using var request = new HttpRequestMessage(HttpMethod.Get,
            "https://openidconnect.googleapis.com/v1/userinfo");
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", tokens.AccessToken);
        using var response = await client.SendAsync(request, ct);
        response.EnsureSuccessStatusCode();
        var identity = await response.Content.ReadFromJsonAsync<Identity>(cancellationToken: ct);
        if (identity is not { EmailVerified: true } || string.IsNullOrWhiteSpace(identity.Sub) ||
            identity.Sub.Length > 200 || string.IsNullOrWhiteSpace(identity.Email) || identity.Email.Length > 256)
            throw Failed("Google did not return a verified account identity.");

        return new(identity.Sub, identity.Email, tokens.RefreshToken, tokens.Scope!);
    }

    internal async Task<string?> RefreshAsync(string refreshToken, CancellationToken ct)
    {
        var tokens = await PostTokensAsync(new Dictionary<string, string>
        {
            ["grant_type"] = "refresh_token",
            ["refresh_token"] = refreshToken,
        }, ct);
        if (tokens?.Scope is { } scope && !HasReadOnlyCalendarGrant(scope))
            return null;

        return tokens?.AccessToken;
    }

    internal async Task RevokeAsync(string refreshToken, CancellationToken ct)
    {
        using var form = new FormUrlEncodedContent(new Dictionary<string, string> { ["token"] = refreshToken });
        using var response = await client.PostAsync("https://oauth2.googleapis.com/revoke", form, ct);
        if (response.StatusCode != HttpStatusCode.BadRequest)
            response.EnsureSuccessStatusCode();
    }

    private async Task<Tokens?> PostTokensAsync(Dictionary<string, string> values, CancellationToken ct)
    {
        values["client_id"] = options.Value.ClientId!;
        values["client_secret"] = options.Value.ClientSecret!;
        using var form = new FormUrlEncodedContent(values);
        using var response = await client.PostAsync("https://oauth2.googleapis.com/token", form, ct);
        if (response.StatusCode == HttpStatusCode.BadRequest)
        {
            var error = await response.Content.ReadFromJsonAsync<TokenError>(cancellationToken: ct);
            if (error?.Error == "invalid_grant")
                return null;
        }
        response.EnsureSuccessStatusCode();
        var tokens = await response.Content.ReadFromJsonAsync<Tokens>(cancellationToken: ct);
        if (tokens is null || string.IsNullOrWhiteSpace(tokens.AccessToken) ||
            !string.Equals(tokens.TokenType, "Bearer", StringComparison.OrdinalIgnoreCase))
            throw Failed("Google returned an invalid authorization response.");

        return tokens;
    }

    private static bool HasReadOnlyCalendarGrant(string? scope)
    {
        if (scope is null)
            return false;

        var granted = scope.Split(' ', StringSplitOptions.RemoveEmptyEntries).ToHashSet(StringComparer.Ordinal);
        return granted.Contains(CalendarListScope) && granted.Contains(CalendarEventsScope)
            && granted.All(value => value is CalendarListScope or CalendarEventsScope or EmailScope or "openid" or "email");
    }

    private static CalendarException Failed(string message) => new(CalendarErrorCode.ProviderAuthFailed, message);

    private sealed record Tokens(
        [property: JsonPropertyName("access_token")] string? AccessToken,
        [property: JsonPropertyName("refresh_token")] string? RefreshToken,
        [property: JsonPropertyName("token_type")] string? TokenType,
        string? Scope);

    private sealed record TokenError(string? Error);
    private sealed record Identity(string? Sub, string? Email,
        [property: JsonPropertyName("email_verified")] bool EmailVerified);
}

internal sealed record GoogleCalendarGrant(string AccountId, string Email, string RefreshToken, string Scope);
