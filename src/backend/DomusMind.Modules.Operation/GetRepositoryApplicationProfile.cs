using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class GetRepositoryApplicationProfile
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/application/profile",
        async (IQueryDispatcher queries, CancellationToken ct) => await OperationHttp.Run(async () => Results.Ok(await queries.Dispatch(new Query(), ct))))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryApplicationProfile>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden);
    internal sealed record Query : IQuery<RepositoryApplicationProfile>;
    internal sealed class Handler(ICurrentUser user, IRepositoryApplicationProfile profile, OperatorApplicationAccess access,
        IRepositoryOperatorProfile reviewProfile, OperatorRepositoryAccess review) : IQueryHandler<Query, RepositoryApplicationProfile>
    {
        public async Task<RepositoryApplicationProfile> Handle(Query query, CancellationToken ct)
        {
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current || !await access.PermittedAsync(current.NodeId, ct)
                || reviewProfile.Current(owner) is not { } reviewer || reviewer.NodeId != current.NodeId || !await review.PermittedAsync(current.NodeId, ct))
                throw new OperationException(OperationCodes.ApplicationForbidden);
            var enrollment = await access.EnrollmentAsync(current.NodeId, ct);
            return new(current.Revision, current.NodeId, enrollment?.NodeName ?? "", enrollment is not null);
        }
    }
}
