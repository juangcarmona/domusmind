using Microsoft.Extensions.Logging;

namespace DomusMind.Node.Telemetry;

/// <summary>
/// Every log line the node writes (section 08: source-generated, unique event IDs, 5300 to 5399 for the node).
/// Fields are limited to request/execution id, capability id, outcome, reason code and an exception type name. Never a request payload,
/// policy content, path, unit name or exception message (QR-PLATFORM-TELEMETRY-PRIVACY).
/// </summary>
public static partial class NodeLog
{
    [LoggerMessage(EventId = 5301, EventName = "RequestCompleted", Level = LogLevel.Information,
        Message = "Request {RequestId} for {CapabilityId} completed: {Outcome}, reason {ReasonCode}")]
    public static partial void RequestCompleted(ILogger logger, string requestId, string capabilityId, string outcome, string reasonCode);

    [LoggerMessage(EventId = 5302, EventName = "RequestRefused", Level = LogLevel.Warning,
        Message = "Request {RequestId} for {CapabilityId} refused: {ReasonCode}")]
    public static partial void RequestRefused(ILogger logger, string requestId, string capabilityId, string reasonCode);

    [LoggerMessage(EventId = 5303, EventName = "ActionOutcomeUnknown", Level = LogLevel.Warning,
        Message = "Request {RequestId} for {CapabilityId} has an unknown outcome: {ReasonCode}; it will not be retried")]
    public static partial void ActionOutcomeUnknown(ILogger logger, string requestId, string capabilityId, string reasonCode);

    [LoggerMessage(EventId = 5304, EventName = "RequestFailureType", Level = LogLevel.Error,
        Message = "Request {RequestId} for {CapabilityId} hit {FailureType}")]
    public static partial void RequestFailureType(ILogger logger, string requestId, string capabilityId, string failureType);

    [LoggerMessage(EventId = 5305, EventName = "PollFailed", Level = LogLevel.Warning,
        Message = "Poll failed with {FailureType}; the node will back off and retry")]
    public static partial void PollFailed(ILogger logger, string failureType);

    [LoggerMessage(EventId = 5306, EventName = "NodeEnrolled", Level = LogLevel.Information,
        Message = "Node {NodeName} enrolled with the core")]
    public static partial void NodeEnrolled(ILogger logger, string nodeName);

    [LoggerMessage(EventId = 5307, EventName = "ExecutionPollFailed", Level = LogLevel.Warning,
        Message = "Execution polling hit {FailureType}; new execution waits for reconciliation")]
    public static partial void ExecutionPollFailed(ILogger logger, string failureType);
    [LoggerMessage(EventId = 5308, EventName = "ExecutionFailed", Level = LogLevel.Warning,
        Message = "Execution {ExecutionId} ended without success: {ReasonCode}")]
    public static partial void ExecutionFailed(ILogger logger, Guid executionId, string reasonCode);
}
