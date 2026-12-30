using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Agents;

internal static class GetOperatorSuricata
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata",
        async (IQueryDispatcher queries, CancellationToken ct) => (await queries.Dispatch(new Query(), ct)).ToHttp(Results.Ok))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<OperatorSuricataProfile>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query : IQuery<CallResult<OperatorSuricataProfile>>;
    internal sealed class Handler(ICurrentUser user, OperatorNodeAdmission admission) : IQueryHandler<Query, CallResult<OperatorSuricataProfile>>
    {
        public async Task<CallResult<OperatorSuricataProfile>> Handle(Query query, CancellationToken ct) =>
            user.UserId is { } owner && await admission.ProfileAsync(owner, ct) is { } profile
                ? CallResult<OperatorSuricataProfile>.Ok(profile) : CallResult<OperatorSuricataProfile>.Failed(CallStatus.Forbidden);
    }
}
