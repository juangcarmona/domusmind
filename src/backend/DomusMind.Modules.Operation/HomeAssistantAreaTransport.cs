using System.Net.WebSockets;
using System.Text.Json;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal interface IHomeAreaPreviewAdapter
{
    Task<IReadOnlyDictionary<string, string>> ListAreaAssignmentsAsync(Guid connectionId, IReadOnlySet<string> candidateIds, CancellationToken cancellationToken);
}

internal sealed partial class HomeAssistantReadTransport : IHomeAreaPreviewAdapter
{
    public async Task<IReadOnlyDictionary<string, string>> ListAreaAssignmentsAsync(Guid connectionId, IReadOnlySet<string> candidateIds, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            if (!TryConnection(connectionId, out var endpoint, out var tokenFile)
                || await ReadTokenAsync(tokenFile, timeout.Token) is not { } token)
                throw AreasUnavailable();

            using var client = clients.CreateClient(ClientName);
            using var socket = new ClientWebSocket();
            using var suppression = SuppressInstrumentationScope.Begin();
            var websocket = new UriBuilder(endpoint) { Scheme = "wss", Path = "/api/websocket" }.Uri;
            await socket.ConnectAsync(websocket, client, timeout.Token);

            if (ReadString(await ReadAreaMessageAsync(socket, timeout.Token), "type") != "auth_required")
                throw AreasUnavailable();
            await SendAreaMessageAsync(socket, new { type = "auth", access_token = token }, timeout.Token);
            if (ReadString(await ReadAreaMessageAsync(socket, timeout.Token), "type") != "auth_ok")
                throw AreasUnavailable();

            var areas = await ReadRegistryAsync(socket, 1, "config/area_registry/list", timeout.Token);
            var devices = await ReadRegistryAsync(socket, 2, "config/device_registry/list", timeout.Token);
            var entities = await ReadRegistryAsync(socket, 3, "config/entity_registry/list", timeout.Token);
            return ReadAreaAssignments(areas, devices, entities, candidateIds);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw AreasUnavailable();
        }
        catch (Exception error) when (error is HttpRequestException or WebSocketException or IOException or
            UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            throw AreasUnavailable();
        }
    }

    private static Task SendAreaMessageAsync(WebSocket socket, object message, CancellationToken cancellationToken) =>
        socket.SendAsync(new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(message)),
            WebSocketMessageType.Text, true, cancellationToken);

    private static async Task<JsonElement> ReadAreaMessageAsync(WebSocket socket, CancellationToken cancellationToken)
    {
        var buffer = new byte[8192];
        using var message = new MemoryStream();
        while (true)
        {
            var frame = await socket.ReceiveAsync(buffer.AsMemory(), cancellationToken);
            if (frame.MessageType != WebSocketMessageType.Text || message.Length + frame.Count > MaxCatalogueBytes)
                throw AreasUnavailable();

            message.Write(buffer, 0, frame.Count);
            if (!frame.EndOfMessage)
                continue;

            message.Position = 0;
            using var document = await JsonDocument.ParseAsync(message, cancellationToken: cancellationToken);
            return document.RootElement.Clone();
        }
    }

    private static async Task<JsonElement> ReadRegistryAsync(WebSocket socket, int id, string type, CancellationToken cancellationToken)
    {
        await SendAreaMessageAsync(socket, new { id, type }, cancellationToken);
        var reply = await ReadAreaMessageAsync(socket, cancellationToken);
        if (ReadString(reply, "type") != "result" ||
            !reply.TryGetProperty("id", out var messageId) || messageId.ValueKind != JsonValueKind.Number ||
            !messageId.TryGetInt32(out var actualId) || actualId != id ||
            !reply.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True ||
            !reply.TryGetProperty("result", out var entries) || entries.ValueKind != JsonValueKind.Array ||
            entries.GetArrayLength() > MaxCatalogueEntities)
            throw AreasUnavailable();

        return entries;
    }

    internal static IReadOnlyDictionary<string, string> ReadAreaAssignments(
        JsonElement areas, JsonElement devices, JsonElement entities, IReadOnlySet<string> candidateIds)
    {
        var areaNames = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var area in areas.EnumerateArray())
        {
            var id = RegistryId(area, "area_id");
            var name = ReadString(area, "name")?.Trim();
            if (id is null)
                throw AreasUnavailable();
            if (name is { Length: > 0 and <= ReadHome.MaxRoomAndHomeLength } && !name.Any(char.IsControl) &&
                !areaNames.TryAdd(id, name))
                throw AreasUnavailable();
        }

        var deviceLinks = new Dictionary<string, (string? Area, string? Parent)>(StringComparer.Ordinal);
        foreach (var device in devices.EnumerateArray())
        {
            var id = RegistryId(device, "id");
            if (id is null || !deviceLinks.TryAdd(id, (RegistryId(device, "area_id"), RegistryId(device, "parent_device_id"))))
                throw AreasUnavailable();
        }

        var considered = new HashSet<string>(StringComparer.Ordinal);
        var assignments = new Dictionary<string, string>(StringComparer.Ordinal);
        foreach (var entity in entities.EnumerateArray())
        {
            var entityId = ReadString(entity, "entity_id");
            if (entityId is null || !IsEntityId(entityId))
                throw AreasUnavailable();
            if (!candidateIds.Contains(entityId))
                continue;
            if (!considered.Add(entityId))
                throw AreasUnavailable();

            var areaId = RegistryId(entity, "area_id") ??
                FindDeviceArea(RegistryId(entity, "device_id"), deviceLinks);
            if (areaId is not null && areaNames.TryGetValue(areaId, out var area))
                assignments.Add(entityId, area);
        }

        return assignments;
    }

    private static string? FindDeviceArea(string? id, Dictionary<string, (string? Area, string? Parent)> links)
    {
        // A malformed cycle or an overly long chain provides no trustworthy assignment.
        for (var depth = 0; id is not null && depth < 16 && links.TryGetValue(id, out var link); depth++)
        {
            if (link.Area is not null)
                return link.Area;
            id = link.Parent;
        }

        return null;
    }

    private static string? RegistryId(JsonElement entry, string property)
    {
        if (entry.ValueKind != JsonValueKind.Object)
            throw AreasUnavailable();
        if (!entry.TryGetProperty(property, out var value) || value.ValueKind == JsonValueKind.Null)
            return null;
        return value.ValueKind == JsonValueKind.String && value.GetString() is { Length: > 0 and <= 255 } id
            ? id : throw AreasUnavailable();
    }

    private static HttpRequestException AreasUnavailable() => new("Home Assistant areas could not be read.");
}
