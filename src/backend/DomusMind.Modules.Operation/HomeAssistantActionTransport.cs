using System.Net;
using System.Net.Http.Json;
using DomusMind.Modules.Operation.Contracts;
using OpenTelemetry;

namespace DomusMind.Modules.Operation;

internal sealed partial class HomeAssistantReadTransport
{
    private sealed record ServiceRoute(string Domain, string Service)
    {
        internal HomeActionOperation Operation =>
            new($"call-service:{Domain}.{Service}", $"home-assistant-rest-service-v1:{Domain}.{Service}");
    }

    public HomeActionOperation? OperationFor(string entityId, HomeActionVerb verb) => ResolveService(entityId, verb)?.Operation;

    public async Task<HomeSendResult> SendAsync(Guid connectionId, string entityId, HomeActionVerb verb, CancellationToken cancellationToken)
    {
        var route = ResolveService(entityId, verb);
        if (route is null)
            return HomeSendResult.Rejected;

        HttpRequestMessage? prepared;
        try
        {
            prepared = await CreateRequestAsync(connectionId, HttpMethod.Post, $"/api/services/{route.Domain}/{route.Service}", cancellationToken);
        }
        catch (Exception error) when (error is IOException or UnauthorizedAccessException or ArgumentException or NotSupportedException)
        {
            return HomeSendResult.Rejected;
        }
        if (prepared is null)
            return HomeSendResult.Rejected;

        using var request = prepared;
        request.Version = HttpVersion.Version11;
        request.VersionPolicy = HttpVersionPolicy.RequestVersionExact;
        request.Headers.ConnectionClose = true;
        request.Content = JsonContent.Create(new { entity_id = entityId });

        try
        {
            using var client = clients.CreateClient(ClientName);
            using var suppression = SuppressInstrumentationScope.Begin();
            // The action response can contain other entities. HomeActions verifies only the authorized target with a separate read.
            using var response = await client.SendAsync(request, HttpCompletionOption.ResponseHeadersRead, cancellationToken);
            if (response.IsSuccessStatusCode)
                return HomeSendResult.Accepted;
        }
        catch (HttpRequestException)
        {
            // The provider may have accepted the action before the error. Preserve uncertainty and redact its response.
        }

        throw new HttpRequestException("Home Assistant did not confirm accepting the action.");
    }

    private static ServiceRoute? ResolveService(string entityId, HomeActionVerb verb)
    {
        if (!IsReadableEntity(entityId))
            return null;
        var domain = entityId[..entityId.IndexOf('.')];
        return ResolveDomainService(domain, verb);
    }

    private static ServiceRoute? ResolveDomainService(string domain, HomeActionVerb verb) => (domain, verb) switch
    {
        ("light" or "switch" or "fan", HomeActionVerb.TurnOn) => new(domain, "turn_on"),
        ("light" or "switch" or "fan", HomeActionVerb.TurnOff) => new(domain, "turn_off"),
        ("cover", HomeActionVerb.Open) => new(domain, "open_cover"),
        ("cover", HomeActionVerb.Close) => new(domain, "close_cover"),
        ("lock", HomeActionVerb.Lock) => new(domain, "lock"),
        ("lock", HomeActionVerb.Unlock) => new(domain, "unlock"),
        _ => null,
    };
}
