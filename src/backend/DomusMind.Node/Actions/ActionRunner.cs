using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;

namespace DomusMind.Node.Actions;

/// <summary>Runs the one catalogue action. The unit comes from the policy entry, never from the request.</summary>
public sealed class ActionRunner(IUnitControl units, IIdempotencyStore store, ResultReporter reporter)
{
    public Task<NodeResult> RunAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
