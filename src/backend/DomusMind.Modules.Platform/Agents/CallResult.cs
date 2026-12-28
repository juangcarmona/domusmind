using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Platform.Agents;

internal enum CallStatus
{
    Ok,
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
    Invalid,
    Exhausted,
    Unavailable,

    /// <summary>The call is live but names something that does not exist (an unknown delegation key). Not a lost lease.</summary>
    Unprocessable,
}

/// <summary>What a use case of this module tells its endpoint. Handlers decide; endpoints only translate to HTTP.</summary>
internal sealed record CallResult<T>(CallStatus Status, T? Value = default)
{
    public static CallResult<T> Ok(T value) => new(CallStatus.Ok, value);

    public static CallResult<T> Failed(CallStatus status) => new(status);

    /// <summary>The HTTP form of a refusal. <paramref name="ok"/> builds the success response from the value.</summary>
    public IResult ToHttp(Func<T, IResult> ok) => Status switch
    {
        CallStatus.Ok => ok(Value!),
        CallStatus.Unauthorized => Results.Unauthorized(),
        CallStatus.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        CallStatus.NotFound => Results.NotFound(),
        CallStatus.Invalid => Results.BadRequest(),
        CallStatus.Unprocessable => Results.UnprocessableEntity(),
        CallStatus.Exhausted => Results.StatusCode(StatusCodes.Status429TooManyRequests),
        CallStatus.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.Conflict(),
    };
}
