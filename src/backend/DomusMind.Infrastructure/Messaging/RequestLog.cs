using Microsoft.Extensions.Logging;

namespace DomusMind.Infrastructure.Messaging;

/// <summary>
/// Completion log of the request chain (ADR-0025). Carries the request type name, the outcome, the duration and
/// the correlation id. It never carries request or response content or exception messages.
/// </summary>
internal static partial class RequestLog
{
    public const string Success = "success";
    public const string ValidationFailed = "validation_failed";
    public const string Failed = "failed";

    [LoggerMessage(
        EventId = 2501,
        Level = LogLevel.Information,
        Message = "Request {RequestType} completed: {Outcome} in {ElapsedMilliseconds} ms, failure {FailureType}, correlation {CorrelationId}")]
    public static partial void Completed(
        ILogger logger,
        string requestType,
        string outcome,
        long elapsedMilliseconds,
        string failureType,
        string correlationId);
}
