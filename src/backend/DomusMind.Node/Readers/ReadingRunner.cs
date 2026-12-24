using DomusMind.Node.Actions;
using DomusMind.Node.Policy;
using DomusMind.Node.Protocol;
using DomusMind.Node.Reporting;

namespace DomusMind.Node.Readers;

/// <summary>Runs the catalogue readings. Arguments come from the matching policy entry.</summary>
public sealed class ReadingRunner(IHostProbe probe, IUnitControl units, ResultReporter reporter)
{
    public Task<NodeResult> ReadAsync(NodeRequest request, PolicyState policy, CancellationToken cancellationToken) =>
        throw new NotImplementedException();
}
