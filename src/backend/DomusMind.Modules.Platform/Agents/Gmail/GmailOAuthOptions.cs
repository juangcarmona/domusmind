namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed class GmailOAuthOptions
{
    internal const string Section = "Gmail";
    public string? ClientId { get; set; }
    public string? ClientSecret { get; set; }
    public string[] AllowedRedirectUris { get; set; } = [];

    internal bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) || !string.IsNullOrWhiteSpace(ClientSecret)
        || AllowedRedirectUris.Any(uri => !string.IsNullOrWhiteSpace(uri));

    internal bool IsValid() => !IsConfigured ||
        (!string.IsNullOrWhiteSpace(ClientId) && !string.IsNullOrWhiteSpace(ClientSecret)
            && AllowedRedirectUris.Any(ValidCallback)
            && AllowedRedirectUris.All(uri => string.IsNullOrWhiteSpace(uri) || ValidCallback(uri)));

    internal bool AllowsCallback(string callback) =>
        IsConfigured && AllowedRedirectUris.Contains(callback, StringComparer.Ordinal) && ValidCallback(callback);

    private static bool ValidCallback(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri)
        && (uri.Scheme == "https" || (uri.Scheme == "http" && uri.IsLoopback))
        && uri.AbsolutePath == "/settings/oauth/gmail/callback"
        && uri.Query.Length == 0 && uri.Fragment.Length == 0 && uri.UserInfo.Length == 0;
}
