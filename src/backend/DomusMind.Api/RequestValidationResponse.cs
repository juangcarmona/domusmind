using DomusMind.Application.Abstractions.Validation;

namespace DomusMind.Api;

/// <summary>
/// HTTP 400 body for a request rejected by the validation decorator (ADR-0025). It carries error codes only and
/// never echoes the submitted field values.
/// </summary>
public static class RequestValidationResponse
{
    public const string Code = "validation_failed";

    public static object Create(RequestValidationException exception, string traceId)
        => new
        {
            code = Code,
            errors = exception.Errors,
            traceId,
        };
}
