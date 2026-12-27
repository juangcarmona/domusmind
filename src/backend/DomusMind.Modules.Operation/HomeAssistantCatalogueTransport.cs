using System.Net;
using System.Text.Json;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeAssistantReadTransport
{
    internal const int MaxCatalogueBytes = 4 * 1024 * 1024;
    private const int MaxCatalogueEntities = 4096;

    public async Task<IReadOnlyCollection<string>> DiscoverAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            using var request = await CreateRequestAsync(connectionId, HttpMethod.Get, "/api/states", timeout.Token)
                ?? throw CatalogueUnavailable();
            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode != HttpStatusCode.OK)
                throw CatalogueUnavailable();

            await response.Content.LoadIntoBufferAsync(MaxCatalogueBytes, timeout.Token);
            await using var content = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: timeout.Token);
            return ReadCatalogue(document.RootElement);
        }
        catch (OperationCanceledException) when (!cancellationToken.IsCancellationRequested)
        {
            throw CatalogueUnavailable();
        }
        catch (Exception error) when (error is HttpRequestException or IOException or UnauthorizedAccessException or JsonException or ArgumentException or NotSupportedException)
        {
            throw CatalogueUnavailable();
        }
    }

    private static string[] ReadCatalogue(JsonElement states)
    {
        if (states.ValueKind != JsonValueKind.Array || states.GetArrayLength() > MaxCatalogueEntities)
            throw CatalogueUnavailable();

        var entityIds = new HashSet<string>(StringComparer.Ordinal);
        foreach (var state in states.EnumerateArray())
        {
            var id = ReadString(state, "entity_id");
            if (id is null || !IsEntityId(id) || !entityIds.Add(id))
                throw CatalogueUnavailable();
        }

        return [.. entityIds.Where(id => IsReadableEntity(id) || IsCameraEntity(id)).Order(StringComparer.Ordinal)];
    }

    private static HttpRequestException CatalogueUnavailable() => new("Home Assistant catalogue could not be read.");
}
