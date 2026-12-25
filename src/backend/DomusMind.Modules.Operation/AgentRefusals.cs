using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Http;

namespace DomusMind.Modules.Operation;

/// <summary>Maps why no agent principal could be derived to the status code every agent route answers with.</summary>
internal static class AgentRefusals
{
    public static IResult Of(AgentRefusal? refusal) => refusal switch
    {
        AgentRefusal.Unauthorized => Results.Unauthorized(),
        AgentRefusal.Forbidden => Results.StatusCode(StatusCodes.Status403Forbidden),
        AgentRefusal.NotFound => Results.NotFound(),
        _ => Results.Conflict(),
    };
}
