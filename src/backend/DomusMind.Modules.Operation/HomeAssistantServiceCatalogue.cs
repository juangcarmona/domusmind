using System.Net;
using System.Text.Json;
using DomusMind.Modules.Operation.Contracts;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeAssistantReadTransport
{
    internal async Task<IReadOnlyList<string>> ListCompatibleServicesAsync(Guid connectionId, CancellationToken cancellationToken)
    {
        using var timeout = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
        timeout.CancelAfter(RequestTimeout);
        try
        {
            using var request = await CreateRequestAsync(connectionId, HttpMethod.Get, "/api/services", timeout.Token)
                ?? throw CatalogueUnavailable();
            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, timeout.Token);
            if (response.StatusCode != HttpStatusCode.OK)
                throw CatalogueUnavailable();

            await response.Content.LoadIntoBufferAsync(MaxCatalogueBytes, timeout.Token);
            await using var content = await response.Content.ReadAsStreamAsync(timeout.Token);
            using var document = await JsonDocument.ParseAsync(content, cancellationToken: timeout.Token);
            return ReadCompatibleServices(document.RootElement);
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

    private static string[] ReadCompatibleServices(JsonElement catalogue)
    {
        if (catalogue.ValueKind != JsonValueKind.Array || catalogue.GetArrayLength() > MaxCatalogueEntities)
            throw CatalogueUnavailable();

        var verbs = Enum.GetValues<HomeActionVerb>();
        var compatible = new SortedSet<string>(StringComparer.Ordinal);
        foreach (var item in catalogue.EnumerateArray())
        {
            if (ReadString(item, "domain") is not { } domain ||
                !item.TryGetProperty("services", out var services) || services.ValueKind != JsonValueKind.Object)
                throw CatalogueUnavailable();

            foreach (var verb in verbs)
                if (ResolveDomainService(domain, verb) is { } route && services.TryGetProperty(route.Service, out var service) &&
                    service.ValueKind == JsonValueKind.Object)
                    compatible.Add($"{route.Domain}.{route.Service}");
        }

        return [.. compatible];
    }
}
