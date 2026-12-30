using System.Net;
using System.Net.Http.Json;
using System.Net.WebSockets;
using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeAssistantReadTransport
{
    // Pilot scope is the native climate entity contract. Scripts, scenes, areas, and cross-domain targets
    // are not authorized by climate applicability or by an entity ID supplied by an agent.
    private const string ClimateDomain = "climate";

    public async Task<IReadOnlyList<HomeDeviceAction>> DiscoverAsync(Guid connectionId, string entityId, CancellationToken ct)
    {
        if (!IsEntityId(entityId) || !entityId.StartsWith(ClimateDomain + ".", StringComparison.Ordinal))
            return [];

        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            var state = await ReadActionJsonAsync(connectionId, "/api/states/" + entityId, 128 * 1024, timeout.Token);
            if (state is not { } entity || ReadState(entity, entityId) is null)
                return [];
            var catalogue = await ReadActionJsonAsync(connectionId, "/api/services", MaxCatalogueBytes, timeout.Token);
            if (catalogue is not { } services) return [];
            var unit = ReadString(ObjectProperty(entity, "attributes"), "temperature_unit");
            if (unit is not ("°C" or "°F"))
            {
                unit = await ReadClimateUnitAsync(connectionId, timeout.Token);
            }
            return ReadDiscoveredServices(services, entity, unit);
        }
        catch (Exception error) when (IsDiscoveryFailure(error))
        {
            return [];
        }
    }

    private async Task<string?> ReadClimateUnitAsync(Guid connectionId, CancellationToken ct)
    {
        try
        {
            var configuration = await ReadActionJsonAsync(connectionId, "/api/config", 128 * 1024, ct);
            if (configuration is { } settings)
                return ReadString(ObjectProperty(settings, "unit_system"), "temperature");

            using var client = clients.CreateClient(ClientName);
            using var socket = new ClientWebSocket();
            using var suppression = SuppressInstrumentationScope.Begin();
            await ConnectWebSocketAsync(connectionId, socket, client, ct);
            var result = await ReadWebSocketResultAsync(socket, 1, "get_config", ct);
            return ReadString(ObjectProperty(result, "unit_system"), "temperature");
        }
        catch (Exception error) when (IsDiscoveryFailure(error))
        {
            return null;
        }
    }

    private async Task<JsonElement?> ReadActionJsonAsync(Guid connectionId, string path, long limit, CancellationToken ct)
    {
        using var request = await CreateRequestAsync(connectionId, HttpMethod.Get, path, ct);
        if (request is null) return null;
        using var client = clients.CreateClient(ClientName);
        using var suppression = SuppressInstrumentationScope.Begin();
        using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
        if (response.StatusCode != HttpStatusCode.OK) return null;
        await response.Content.LoadIntoBufferAsync(limit, ct);
        await using var stream = await response.Content.ReadAsStreamAsync(ct);
        using var document = await JsonDocument.ParseAsync(stream, cancellationToken: ct);
        return document.RootElement.Clone();
    }

    public async Task<HomeSendResult> SendDiscoveredAsync(Guid connectionId, HomePreparedAction action, CancellationToken ct)
    {
        if (!IsEntityId(action.EntityId) || !action.EntityId.StartsWith(ClimateDomain + ".", StringComparison.Ordinal) ||
            !IsEntityId(action.Operation) || !action.Operation.StartsWith(ClimateDomain + ".", StringComparison.Ordinal) ||
            action.Arguments.Keys.Any(key => !IsActionField(key)))
            return HomeSendResult.Rejected;

        var service = action.Operation[(ClimateDomain.Length + 1)..];
        HttpRequestMessage? prepared;
        try
        {
            prepared = await CreateRequestAsync(connectionId, HttpMethod.Post, $"/api/services/{ClimateDomain}/{service}", ct);
        }
        catch (Exception error) when (IsDiscoveryFailure(error))
        {
            return HomeSendResult.Rejected;
        }
        if (prepared is null) return HomeSendResult.Rejected;

        using var request = prepared;
        request.Version = HttpVersion.Version11;
        request.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        request.Headers.ConnectionClose = true;
        var body = new Dictionary<string, JsonElement>(action.Arguments, StringComparer.Ordinal)
        {
            ["entity_id"] = JsonSerializer.SerializeToElement(action.EntityId),
        };
        request.Content = JsonContent.Create(body);
        try
        {
            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, ct);
            if (response.IsSuccessStatusCode) return HomeSendResult.Accepted;
        }
        catch (HttpRequestException)
        {
            // A request with an uncertain result is not retried. The response can include unrelated states.
        }
        throw new HttpRequestException("Home Assistant did not confirm accepting the action.");
    }

    public async Task<HomeReportedState?> ReadDiscoveredResultAsync(Guid connectionId, HomePreparedAction action,
        DateTimeOffset sentAt, CancellationToken ct)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(ct);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            var result = await ReadActionJsonAsync(connectionId, "/api/states/" + action.EntityId, 128 * 1024, timeout.Token);
            if (result is not { } state || ReadState(state, action.EntityId) is not { } observation || observation.ObservedAt < sentAt ||
                observation.ObservedAt > DateTimeOffset.UtcNow || action.Arguments.Count == 0)
                return null;

            var attributes = ObjectProperty(state, "attributes");
            foreach (var argument in action.Arguments)
            {
                var actual = argument.Key == "hvac_mode" ? Property(state, "state") : Property(attributes, argument.Key);
                if (!SameValue(actual, argument.Value)) return null;
            }
            var value = string.Join(", ", action.Arguments.Select(argument => $"{argument.Key}={ValueText(argument.Value)}"));
            return new(value, observation.ObservedAt);
        }
        catch (Exception error) when (IsDiscoveryFailure(error))
        {
            return null;
        }
    }

    private static bool SameValue(JsonElement actual, JsonElement expected) =>
        actual.ValueKind == JsonValueKind.Number && expected.ValueKind == JsonValueKind.Number
            ? actual.TryGetDecimal(out var observed) && expected.TryGetDecimal(out var requested) && observed == requested
            : actual.ValueKind == expected.ValueKind && ValueText(actual) == ValueText(expected);

    private static string ValueText(JsonElement value) =>
        value.ValueKind == JsonValueKind.String ? value.GetString()! : value.GetRawText();

    private static bool IsDiscoveryFailure(Exception error) => error is HttpRequestException or IOException or
        UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException or OperationCanceledException or WebSocketException;
}
