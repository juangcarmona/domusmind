using System.Diagnostics.Metrics;
using System.Net;
using System.Net.Http.Headers;
using System.Text.Json;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed class HomeAssistantReadOptions
{
    internal const string Section = "Operation:HomeAssistant";
    public Dictionary<string, HomeAssistantReadConnection> Connections { get; set; } = new(StringComparer.OrdinalIgnoreCase);
}

internal sealed class HomeAssistantReadConnection
{
    public string? Endpoint { get; set; }
    public string? TokenFile { get; set; }
    public string? Label { get; set; }
}

/// <summary>Reads one state from the deployment's connection. The Operation module checks the household grant before and after the read.</summary>
internal sealed partial class HomeAssistantReadTransport(IHttpClientFactory clients, IOptions<HomeAssistantReadOptions> options)
    : IHomeReadingAdapter, IHomeActionAdapter, IHomeDiscoveryAdapter, IHomeDeviceClassReader
{
    internal const string ClientName = "DomusMind.Operation.HomeAssistantRead";
    internal static readonly TimeSpan RequestTimeout = TimeSpan.FromSeconds(10);
    public string RequiredDefinition => HomeOperatorChanges.ReadStateDefinition;

    public async Task<HomeObservation?> ReadAsync(Guid connectionId, string entityId, CancellationToken cancellationToken)
    {
        if (!IsReadableEntity(entityId))
            return null;

        try
        {
            using var request = await CreateRequestAsync(connectionId, HttpMethod.Get, "/api/states/" + entityId, cancellationToken)
                ?? throw Unavailable();

            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            using var response = await client.SendAsync(request, cancellationToken);
            if (response.StatusCode == HttpStatusCode.NotFound)
                return null;
            if (response.StatusCode != HttpStatusCode.OK)
                throw Unavailable();

            await using var content = await response.Content.ReadAsStreamAsync(cancellationToken);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: cancellationToken);
            return ReadState(document.RootElement, entityId);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw Unavailable();
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            // HTTP and file exceptions can include a private address or path.
            throw Unavailable();
        }
    }

    private async Task<HttpRequestMessage?> CreateRequestAsync(
        Guid connectionId, HttpMethod method, string path, CancellationToken cancellationToken)
    {
        if (!TryConnection(connectionId, out var endpoint, out var tokenFile))
            return null;

        var token = await ReadTokenAsync(tokenFile, cancellationToken);
        if (token is null)
            return null;

        var request = new HttpRequestMessage(method, new Uri(endpoint, path));
        request.Headers.Authorization = new AuthenticationHeaderValue("Bearer", token);
        request.Headers.Accept.Add(new MediaTypeWithQualityHeaderValue("application/json"));
        return request;
    }

    private static async Task<string?> ReadTokenAsync(string tokenFile, CancellationToken cancellationToken)
    {
        var file = new FileInfo(tokenFile);
        if (!file.Exists || file.Length is < 1 or > 4096)
            return null;

        var token = (await File.ReadAllTextAsync(file.FullName, cancellationToken)).Trim();
        return token.Length <= 4096 && BearerToken().IsMatch(token) ? token : null;
    }

    internal bool HasMapping(Guid connectionId) => TryConnection(connectionId, out _, out _);

    public bool IsConfigured(Guid connectionId) =>
        TryConnection(connectionId, out _, out var tokenFile) && File.Exists(tokenFile);

    internal IEnumerable<(Guid Id, string? Label)> RegistrableMappings()
    {
        foreach (var (key, mapping) in options.Value.Connections)
        {
            if (Guid.TryParseExact(key, "D", out var id) && id != Guid.Empty && IsConfigured(id))
            {
                var label = mapping.Label?.Trim();
                var displayable = label is { Length: > 0 and <= 100 } &&
                    label.All(character => char.IsLetterOrDigit(character) || character is ' ' or '-' or '_');
                yield return (id, displayable ? label : null);
            }
        }
    }

    public bool SupportsEntity(string entityId) => IsReadableEntity(entityId);

    internal static bool IsReadableEntity(string? entityId) =>
        entityId is not null && IsEntityId(entityId) && !entityId.StartsWith("camera.", StringComparison.Ordinal);

    private static bool IsEntityId(string entityId) => entityId is { Length: > 0 and <= 255 } && EntityId().IsMatch(entityId);

    private bool TryConnection(Guid id, out Uri endpoint, out string tokenFile)
    {
        endpoint = null!;
        tokenFile = string.Empty;
        if (!options.Value.Connections.TryGetValue(id.ToString("D"), out var connection)
            || string.IsNullOrWhiteSpace(connection.TokenFile)
            || !Path.IsPathFullyQualified(connection.TokenFile)
            || !TryEndpoint(connection.Endpoint, out endpoint))
            return false;

        tokenFile = connection.TokenFile;
        return true;
    }

    private static HomeObservation? ReadState(JsonElement state, string entityId)
    {
        var value = ReadString(state, "state");
        if (ReadString(state, "entity_id") != entityId || string.IsNullOrWhiteSpace(value)
            || value is "unknown" or "unavailable")
            return null;

        // last_reported covers unchanged reports. Older Home Assistant versions only provide last_updated.
        if (!TryReadTime(state, "last_reported", out var observedAt)
            && !TryReadTime(state, "last_updated", out observedAt))
            return null;

        var unit = state.TryGetProperty("attributes", out var attributes)
            ? ReadString(attributes, "unit_of_measurement") : null;
        return new HomeObservation(value, unit, entityId, observedAt);
    }

    private static bool TryReadTime(JsonElement element, string property, out DateTimeOffset observedAt)
    {
        observedAt = default;
        return element.TryGetProperty(property, out var value) && value.ValueKind == JsonValueKind.String
            && value.TryGetDateTimeOffset(out observedAt);
    }

    private static string? ReadString(JsonElement element, string property) =>
        element.ValueKind == JsonValueKind.Object && element.TryGetProperty(property, out var value)
        && value.ValueKind == JsonValueKind.String ? value.GetString() : null;

    private static bool TryEndpoint(string? value, out Uri endpoint)
    {
        if (Uri.TryCreate(value, UriKind.Absolute, out var uri) && uri.Scheme == Uri.UriSchemeHttps
            && !string.IsNullOrEmpty(uri.Host) && uri.AbsolutePath == "/"
            && string.IsNullOrEmpty(uri.UserInfo) && string.IsNullOrEmpty(uri.Query) && string.IsNullOrEmpty(uri.Fragment))
        {
            endpoint = uri;
            return true;
        }

        endpoint = null!;
        return false;
    }

    private static HttpRequestException Unavailable() => new("Home Assistant state could not be read.");

    [GeneratedRegex(@"\A[a-z0-9_]+\.[a-z0-9_]+\z", RegexOptions.CultureInvariant)]
    private static partial Regex EntityId();

    [GeneratedRegex(@"\A[A-Za-z0-9._~+/-]+=*\z", RegexOptions.CultureInvariant)]
    private static partial Regex BearerToken();
}

// The default System.Net.Http meter exports the peer address. This transport keeps its meter outside that subscription.
internal sealed class HomeAssistantPrivateMeterFactory : IMeterFactory
{
    private readonly Meter meter = new("DomusMind.Operation.HomeAssistant.Private");

    public Meter Create(MeterOptions options) => meter;

    public void Dispose() => meter.Dispose();
}
