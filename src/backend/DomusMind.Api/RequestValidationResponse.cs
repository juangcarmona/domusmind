using DomusMind.Application.Abstractions.Validation;
using DomusMind.Contracts.Errors;

namespace DomusMind.Api;

/// <summary>Maps a <see cref="RequestValidationException"/> to the shared 400 contract.</summary>
public static class RequestValidationResponse
{
    public const string Code = "validation_failed";

    public static RequestValidationFailedResponse Create(RequestValidationException exception, string traceId)
        => new(Code, exception.Errors, traceId);
}
