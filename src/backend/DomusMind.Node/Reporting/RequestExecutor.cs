using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Readers;

namespace DomusMind.Node.Reporting;

/// <summary>Takes one request through guard and run. Called by the poller.</summary>
public sealed class RequestExecutor(ReadingRunner readings, ActionRunner actions) : IRequestHandler
{
    public Task<NodeResult> ExecuteAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken) =>
        NodeCatalogue.IsAction(request.CapabilityId)
            ? actions.RunAsync(request, policy, cancellationToken)
            : readings.ReadAsync(request, policy, cancellationToken);
}
