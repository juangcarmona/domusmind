using DomusMind.Node.Protocol;

namespace DomusMind.Node.Telemetry;

/// <summary>The node's metrics in the Prometheus text format, written to a textfile (no inbound port, ADR-0019).</summary>
public sealed class NodeMetrics
{
    public void IncrementPolls() => throw new NotImplementedException();

    public void RecordRequest(NodeResultStatus status) => throw new NotImplementedException();

    public void RecordRefusal(string reason) => throw new NotImplementedException();

    public void SetCoreReachable(bool reachable) => throw new NotImplementedException();

    public void SetCertificateExpiryDays(double days) => throw new NotImplementedException();

    public void SetPolicy(PolicyInfo policy) => throw new NotImplementedException();

    public string Render() => throw new NotImplementedException();

    public void WriteTextfile(string directory) => throw new NotImplementedException();
}
