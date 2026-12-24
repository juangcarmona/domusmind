namespace DomusMind.Application.Abstractions.Validation;

/// <summary>
/// Raised by the validation decorator when a request fails its validators. Carries error codes only.
/// </summary>
public sealed class RequestValidationException : Exception
{
    public IReadOnlyList<string> Errors { get; }

    public RequestValidationException(IReadOnlyList<string> errors)
        : base("Request validation failed.")
    {
        Errors = errors;
    }
}
