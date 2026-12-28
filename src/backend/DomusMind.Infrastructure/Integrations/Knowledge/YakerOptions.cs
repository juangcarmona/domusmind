namespace DomusMind.Infrastructure.Integrations.Knowledge;

public sealed class YakerOptions
{
    public const string SectionName = "Yaker";

    public bool Enabled { get; set; }
    public string BaseUrl { get; set; } = "";
    public string TokenEndpoint { get; set; } = "";
    public string Domain { get; set; } = "";
    public YakerClientCredentials Publisher { get; set; } = new();
    public YakerClientCredentials Reader { get; set; } = new();

    public bool IsValid() => !Enabled || (
        IsEndpoint(BaseUrl) && BaseUrl.EndsWith('/') &&
        IsEndpoint(TokenEndpoint) && !string.IsNullOrWhiteSpace(Domain) &&
        Publisher.IsConfigured && Reader.IsConfigured &&
        !string.Equals(Publisher.ClientId, Reader.ClientId, StringComparison.Ordinal));

    private static bool IsEndpoint(string value) =>
        Uri.TryCreate(value, UriKind.Absolute, out var uri) &&
        (uri.Scheme == Uri.UriSchemeHttps || (uri.Scheme == Uri.UriSchemeHttp && uri.IsLoopback)) &&
        string.IsNullOrEmpty(uri.UserInfo) &&
        string.IsNullOrEmpty(uri.Query) &&
        string.IsNullOrEmpty(uri.Fragment);
}

public sealed class YakerClientCredentials
{
    public string ClientId { get; set; } = "";
    public string ClientSecret { get; set; } = "";

    internal bool IsConfigured => !string.IsNullOrWhiteSpace(ClientId) &&
        !string.IsNullOrWhiteSpace(ClientSecret);
}
