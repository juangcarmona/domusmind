using DomusMind.Node.Protocol;
using DomusMind.Node.Telemetry;
using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Reporting;

/// <summary>
/// Builds the result the node reports: source, node clock time, policy version and hash. Counts and logs it with
/// closed fields only; a capability id the catalogue does not know is logged as "unknown".
/// </summary>
public sealed class ResultReporter(string nodeName, TimeProvider clock, NodeMetrics metrics, ILogger logger)
{
    public const string UnknownName = "unknown";

    /// <summary>The catalogue id of the request, or "unknown" when the core sent something outside the catalogue.</summary>
    public static string KnownCapability(NodeRequest request) =>
        NodeCatalogue.IsReading(request.CapabilityId) || NodeCatalogue.IsAction(request.CapabilityId) ? request.CapabilityId : UnknownName;

    public NodeResult Report(
        NodeRequest request,
        PolicyInfo policy,
        NodeResultStatus status,
        string? reasonCode,
        Dictionary<string, string> values,
        string reader,
        string? failureType = null)
    {
        metrics.RecordRequest(status);
        var capability = KnownCapability(request);
        var reason = reasonCode ?? "none";
        if (status == NodeResultStatus.Refused)
        {
            metrics.RecordRefusal(reason);
            NodeLog.RequestRefused(logger, request.RequestId, capability, reason);
        }
        else if (status == NodeResultStatus.Unknown)
        {
            NodeLog.ActionOutcomeUnknown(logger, request.RequestId, capability, reason);
        }
        else
        {
            NodeLog.RequestCompleted(logger, request.RequestId, capability, status.ToString().ToLowerInvariant(), reason);
        }

        if (failureType is not null)
        {
            NodeLog.RequestFailureType(logger, request.RequestId, capability, failureType);
        }

        return new NodeResult(request.RequestId, request.IdempotencyKey, status, reasonCode, values, $"node:{nodeName}/{reader}", clock.GetUtcNow(), policy);
    }
}
