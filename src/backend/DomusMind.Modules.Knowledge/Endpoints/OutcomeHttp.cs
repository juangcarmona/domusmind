using DomusMind.Application.Abstractions.Validation;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Knowledge.Removal;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Translates the outcome a use case decided into HTTP. Endpoints decide nothing themselves.</summary>
internal static class OutcomeHttp
{
    /// <summary>An invalid request leaves through the shared 400 contract; an unnamed actor is 401 on the web route and 409 (stale claim) on the agent route.</summary>
    public static IResult ToHttp<T>(this Outcome<T> outcome, bool agentRoute, Func<T, IResult> ok) => outcome.Failure switch
    {
        Failure.None => ok(outcome.Value!),
        Failure.Invalid => throw new RequestValidationException([outcome.Code!]),
        Failure.NotFound => Results.NotFound(),
        Failure.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        Failure.NoActor => agentRoute ? Results.Conflict() : Results.Unauthorized(),
        Failure.Unavailable => Results.StatusCode(StatusCodes.Status503ServiceUnavailable),
        _ => Results.Conflict(new { error = outcome.Code }),
    };

    /// <summary>Runs a read or an acceptance and answers 503 when the removal gate is closed (ADR-0027 decision 4).</summary>
    public static async Task<Outcome<T>> WhenOpen<T>(Func<Task<Outcome<T>>> run)
    {
        try
        {
            return await run();
        }
        catch (KnowledgeClosedException)
        {
            return Outcome<T>.Fail(Failure.Unavailable, "knowledge.reads_closed");
        }
    }

    public static Outcome<T> NoActor<T>() => Outcome<T>.Fail(Failure.NoActor, "memory.no_actor");
}
