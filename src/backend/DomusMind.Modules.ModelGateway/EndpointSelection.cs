using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// Chooses the endpoint that answers a call (ADR-0028 decision 3): the first configured endpoint that is allowed and lists
/// the requested model. There is no fallback: when none qualifies the call is refused.
/// </summary>
internal class EndpointSelection(IOptions<ModelGatewayOptions> options, IHostEnvironment environment)
{
    public virtual ModelEndpointOptions? Select(string model) =>
        options.Value.Endpoints.FirstOrDefault(endpoint => IsAllowed(endpoint) && endpoint.Models.Contains(model, StringComparer.Ordinal));

    /// <summary>
    /// A hosted endpoint is unselectable until a manager's selection exists (gap recorded in the ticket evidence). A stub is
    /// unselectable outside Development, so a mis-set configuration in a real deployment cannot answer with a stub.
    /// </summary>
    private bool IsAllowed(ModelEndpointOptions endpoint) =>
        endpoint.Kind == EndpointKind.Local
        && (!endpoint.IsStub || environment.IsDevelopment())
        && !string.IsNullOrWhiteSpace(endpoint.Name)
        && Uri.TryCreate(endpoint.BaseUrl, UriKind.Absolute, out _);
}
