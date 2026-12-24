namespace DomusMind.Contracts.Errors;

/// <summary>
/// HTTP 400 body for a request rejected by the validation decorator (ADR-0025). It carries error codes only and
/// never the submitted values.
/// </summary>
public sealed record RequestValidationFailedResponse(
    string Code,
    IReadOnlyList<string> Errors,
    string TraceId);
