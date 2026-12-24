using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Telemetry;

/// <summary>Every log line the node writes. Fields are limited to request id, capability id, outcome and reason code.</summary>
public static class NodeLog
{
    public static void RequestCompleted(ILogger logger, string requestId, string capabilityId, string outcome, string reasonCode) =>
        throw new NotImplementedException();

    public static void RequestRefused(ILogger logger, string requestId, string capabilityId, string reasonCode) =>
        throw new NotImplementedException();
}
