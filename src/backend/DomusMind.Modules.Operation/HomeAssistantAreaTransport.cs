using System.Globalization;
using System.Net.WebSockets;
using System.Text.Json;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed record HomeAreaLabels(string? EntityName, string? DeviceName);
internal sealed record HomeAreaRegistryEntry(string Area, HomeAreaLabels? Display = null, string? DeviceClass = null);

internal interface IHomeAreaPreviewAdapter
{
    Task<IReadOnlyDictionary<string, HomeAreaRegistryEntry>> ListAreaAssignmentsAsync(
        Guid connectionId, IReadOnlySet<string> candidateIds, bool includeLabels, CancellationToken cancellationToken);
}

internal sealed partial class HomeAssistantReadTransport : IHomeAreaPreviewAdapter
{
    public async Task<IReadOnlyDictionary<string, HomeAreaRegistryEntry>> ListAreaAssignmentsAsync(
        Guid connectionId, IReadOnlySet<string> candidateIds, bool includeLabels, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            using var client = clients.CreateClient(ClientName);
            using var socket = new ClientWebSocket();
            using var suppression = SuppressInstrumentationScope.Begin();
            await ConnectWebSocketAsync(connectionId, socket, client, timeout.Token);

            var areas = await ReadRegistryAsync(socket, 1, "config/area_registry/list", timeout.Token);
            var devices = await ReadRegistryAsync(socket, 2, "config/device_registry/list", timeout.Token);
            var entities = await ReadRegistryAsync(socket, 3, "config/entity_registry/list", timeout.Token);
            return ReadAreaAssignments(areas, devices, entities, candidateIds, includeLabels);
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

    private async Task ConnectWebSocketAsync(Guid connectionId, ClientWebSocket socket, HttpClient client, CancellationToken ct)
    {
        if (!TryConnection(connectionId, out var endpoint, out var tokenFile) ||
            await ReadTokenAsync(tokenFile, ct) is not { } token)
            throw AreasUnavailable();

        var websocket = new UriBuilder(endpoint) { Scheme = "wss", Path = "/api/websocket" }.Uri;
        await socket.ConnectAsync(websocket, client, ct);
        if (ReadString(await ReadWebSocketMessageAsync(socket, ct), "type") != "auth_required")
            throw AreasUnavailable();
        await SendWebSocketMessageAsync(socket, new { type = "auth", access_token = token }, ct);
        if (ReadString(await ReadWebSocketMessageAsync(socket, ct), "type") != "auth_ok")
            throw AreasUnavailable();
    }

    private static Task SendWebSocketMessageAsync(WebSocket socket, object message, CancellationToken cancellationToken) =>
        socket.SendAsync(new ArraySegment<byte>(JsonSerializer.SerializeToUtf8Bytes(message)),
            WebSocketMessageType.Text, true, cancellationToken);

    private static async Task<JsonElement> ReadWebSocketMessageAsync(WebSocket socket, CancellationToken cancellationToken)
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
        var entries = await ReadWebSocketResultAsync(socket, id, type, cancellationToken);
        if (entries.ValueKind != JsonValueKind.Array || entries.GetArrayLength() > MaxCatalogueEntities)
            throw AreasUnavailable();
        return entries;
    }

    private static async Task<JsonElement> ReadWebSocketResultAsync(WebSocket socket, int id, string type, CancellationToken ct)
    {
        await SendWebSocketMessageAsync(socket, new { id, type }, ct);
        var reply = await ReadWebSocketMessageAsync(socket, ct);
        if (ReadString(reply, "type") != "result" ||
            !reply.TryGetProperty("id", out var messageId) || messageId.ValueKind != JsonValueKind.Number ||
            !messageId.TryGetInt32(out var actualId) || actualId != id ||
            !reply.TryGetProperty("success", out var success) || success.ValueKind != JsonValueKind.True ||
            !reply.TryGetProperty("result", out var result))
            throw AreasUnavailable();
        return result;
    }

    internal static IReadOnlyDictionary<string, HomeAreaRegistryEntry> ReadAreaAssignments(
        JsonElement areas, JsonElement devices, JsonElement entities, IReadOnlySet<string> candidateIds, bool includeLabels = false)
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

        var deviceLinks = new Dictionary<string, DeviceLink>(StringComparer.Ordinal);
        foreach (var device in devices.EnumerateArray())
        {
            var id = RegistryId(device, "id");
            var display = includeLabels ? RegistryLabel(device, "name_by_user") ?? RegistryLabel(device, "name") : null;
            if (id is null || !deviceLinks.TryAdd(id, new DeviceLink(
                RegistryId(device, "area_id"), RegistryId(device, "parent_device_id"), display)))
                throw AreasUnavailable();
        }

        var considered = new HashSet<string>(StringComparer.Ordinal);
        var assignments = new Dictionary<string, HomeAreaRegistryEntry>(StringComparer.Ordinal);
        foreach (var entity in entities.EnumerateArray())
        {
            var entityId = ReadString(entity, "entity_id");
            if (entityId is null || !IsEntityId(entityId))
                throw AreasUnavailable();
            if (!candidateIds.Contains(entityId))
                continue;
            if (!considered.Add(entityId))
                throw AreasUnavailable();

            var deviceId = RegistryId(entity, "device_id");
            var areaId = RegistryId(entity, "area_id") ?? FindDeviceArea(deviceId, deviceLinks);
            if (areaId is null || !areaNames.TryGetValue(areaId, out var area))
                continue;

            var entityLabel = includeLabels ? RegistryLabel(entity, "name") ?? RegistryLabel(entity, "original_name") : null;
            var deviceLabel = deviceId is not null && deviceLinks.TryGetValue(deviceId, out var device) ? device.Name : null;
            var deviceClass = RegistryLabel(entity, "device_class") ?? RegistryLabel(entity, "original_device_class");
            assignments.Add(entityId, new HomeAreaRegistryEntry(area,
                entityLabel is null && deviceLabel is null ? null : new HomeAreaLabels(entityLabel, deviceLabel), deviceClass));
        }

        return assignments;
    }

    private sealed record DeviceLink(string? Area, string? Parent, string? Name);

    private static string? RegistryLabel(JsonElement entry, string property)
    {
        var label = ReadString(entry, property)?.Trim();
        return label is { Length: > 0 and <= 120 } && !label.Any(character =>
            char.GetUnicodeCategory(character) is UnicodeCategory.Control or UnicodeCategory.Format or
                UnicodeCategory.LineSeparator or UnicodeCategory.ParagraphSeparator) ? label : null;
    }

    private static string? FindDeviceArea(string? id, Dictionary<string, DeviceLink> links)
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
