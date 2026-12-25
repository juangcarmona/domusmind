using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;

namespace DomusMind.Node.Reporting;

/// <summary>Guards, runs and reports one claimed request. The poller depends on this port so the loop is testable.</summary>
public interface IRequestHandler
{
    Task<NodeResult> ExecuteAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken);
}
