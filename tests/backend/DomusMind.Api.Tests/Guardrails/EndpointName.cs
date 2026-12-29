using Microsoft.AspNetCore.Routing;

namespace DomusMind.Api.Tests.Guardrails;

internal static class EndpointName
{
    public static string Verb(RouteEndpoint endpoint) =>
        string.Join(',', endpoint.Metadata.GetMetadata<HttpMethodMetadata>()?.HttpMethods ?? ["ANY"]);

    public static string Of(RouteEndpoint endpoint) => $"{Verb(endpoint)} /{endpoint.RoutePattern.RawText!.Trim('/')}";
}
