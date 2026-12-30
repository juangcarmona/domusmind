using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class HomeReferenceWork
{
    internal static async Task<IResult> RunAsync(WorkTokenSubject? subject, IAgentAuthority authority,
        IPrivateAgentRequests requests, AgentToolRequirement tool, Func<PrivateAgentRequest, Task<HomeReferenceToolResponse>> dispatch, CancellationToken ct)
    {
        var derived = await authority.DeriveAsync(subject, ct);
        if (derived.Principal is not { } principal) return Refusal(derived.Refusal);
        if (!tool.Allows(principal) || await requests.ReadAsync(principal, ct) is not { } request)
            return Results.StatusCode(403);

        var result = await dispatch(request);
        var current = await authority.DeriveAsync(subject, ct);
        return current.Principal is { } stillAllowed && tool.Allows(stillAllowed)
            ? Results.Ok(result)
            : Refusal(current.Refusal ?? AgentRefusal.Forbidden);
    }

    private static IResult Refusal(AgentRefusal? reason) => reason switch
    {
        AgentRefusal.Unauthorized => Results.Unauthorized(),
        AgentRefusal.Forbidden => Results.StatusCode(403),
        AgentRefusal.NotFound => Results.NotFound(),
        _ => Results.Conflict(),
    };
}
