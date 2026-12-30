using DomusMind.Modules.Platform.Contracts;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;

namespace DomusMind.Modules.ModelGateway;

/// <summary>
/// Chooses the endpoint that answers a call (ADR-0028 decision 3): the first configured endpoint that is allowed and lists
/// the requested model. There is no fallback: when none qualifies the call is refused.
/// </summary>
internal class EndpointSelection(IOptions<ModelGatewayOptions> options, IHostEnvironment environment)
{
    /// <summary>Embeddings and any call without a request are local only: document text never leaves the local models.</summary>
    public virtual ModelEndpointOptions? Select(string model) => Select(model, WorkRoutings.LocalOnly);

    /// <summary>The first endpoint that is allowed for the stored <paramref name="routing"/> and lists the model.</summary>
    public virtual ModelEndpointOptions? Select(string model, string routing) =>
        options.Value.Endpoints.FirstOrDefault(endpoint => IsAllowed(endpoint, routing) && endpoint.Models.Contains(model, StringComparer.Ordinal));

    /// <summary>Every endpoint that may answer now. A hosted one needs a manager's selection, so it is not here yet.</summary>
    public IEnumerable<ModelEndpointOptions> Allowed() =>
        options.Value.Endpoints.Where(endpoint => IsAllowed(endpoint, WorkRoutings.HostedAllowed));

    /// <summary>
    /// A hosted endpoint needs both the hosted-allowed routing and a manager's selection (ADR-0028 decision 2), which is not
    /// built, so none is selectable yet (gap recorded in the ticket evidence). A stub is unselectable outside Development, so a
    /// mis-set configuration in a real deployment cannot answer with a stub.
    /// </summary>
    private bool IsAllowed(ModelEndpointOptions endpoint, string routing) =>
        (endpoint.Kind == EndpointKind.Local || (routing == WorkRoutings.HostedAllowed && ManagerSelected(endpoint)))
        && (!endpoint.IsStub || environment.IsDevelopment())
        && !string.IsNullOrWhiteSpace(endpoint.Name)
        && Uri.TryCreate(endpoint.BaseUrl, UriKind.Absolute, out _);

    /// <summary>True when a manager chose this hosted provider. Always false until that selection exists.</summary>
    protected virtual bool ManagerSelected(ModelEndpointOptions endpoint) => false;
}
