using DomusMind.Agents.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.ModelGateway;

/// <summary>What the chat completion use case tells its endpoint: an answer to pass on, or a refusal with its status and code.</summary>
internal sealed record GatewayResult(int StatusCode, string Body, string? EndpointName, string? AnsweredBy)
{
    public static GatewayResult Answer(string body, ModelEndpointOptions endpoint) =>
        new(StatusCodes.Status200OK, body, endpoint.Name, endpoint.IsStub ? AnsweredByKinds.Stub : AnsweredByKinds.Real);

    public static GatewayResult Refusal(int statusCode, string code, string message) =>
        new(statusCode, System.Text.Json.JsonSerializer.Serialize(new { error = new { code, message } }), null, null);

    public static GatewayResult StaleLease() => Refusal(StatusCodes.Status409Conflict, "stale_lease", "The work token no longer names a live claim.");

    public static GatewayResult NoAllowedEndpoint() =>
        Refusal(StatusCodes.Status503ServiceUnavailable, AgentOutcomeCodes.NoAllowedEndpoint, "No allowed model endpoint can answer this request.");

    public static GatewayResult BudgetExhausted() =>
        Refusal(StatusCodes.Status429TooManyRequests, AgentOutcomeCodes.BudgetExhausted, "The model calls or tokens of this request are spent.");

    public static GatewayResult Unavailable(int statusCode, string message) =>
        Refusal(statusCode, AgentOutcomeCodes.ModelUnavailable, message);

    /// <summary>Writes the body as JSON. A successful answer also names the endpoint and whether it was a stub or a real model.</summary>
    public IResult ToHttp(HttpResponse response)
    {
        if (EndpointName is not null) response.Headers[ModelGatewayHeaders.Endpoint] = EndpointName;
        if (AnsweredBy is not null) response.Headers[ModelGatewayHeaders.AnsweredBy] = AnsweredBy;
        return Results.Content(Body, "application/json", statusCode: StatusCode);
    }
}
