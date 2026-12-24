using DomusMind.Node.Protocol;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Reporting;

/// <summary>Builds the result the node reports: source, node clock time and policy version and hash. Counts and logs it.</summary>
public sealed class ResultReporter(string nodeName, TimeProvider clock, NodeMetrics metrics, ILogger logger)
{
    public NodeResult Report(
        NodeRequest request,
        PolicyInfo policy,
        NodeResultStatus status,
        string? reasonCode,
        Dictionary<string, string> values,
        string reader) => throw new NotImplementedException();
}
