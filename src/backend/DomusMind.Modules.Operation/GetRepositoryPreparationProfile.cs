using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Node.Protocol;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

internal static class GetRepositoryPreparationProfile
{
    public static void MapEndpoint(IEndpointRouteBuilder routes) => routes.MapGet("/api/operator-agents/suricata/preparation",
        async (IQueryDispatcher queries, CancellationToken ct) => await OperationHttp.Run(async () => Results.Ok(await queries.Dispatch(new Query(), ct))))
        .RequireAuthorization("PlatformOperator").WithTags("Operator agents")
        .AddEndpointFilter(async (call, next) => { call.HttpContext.Response.Headers.CacheControl = "no-store"; return await next(call); })
        .Produces<RepositoryPreparationProfile>().Produces(StatusCodes.Status401Unauthorized).Produces(StatusCodes.Status403Forbidden);

    internal sealed record Query : IQuery<RepositoryPreparationProfile>;
    internal sealed class Handler(ICurrentUser user, IRepositoryOperatorProfile profile, OperatorRepositoryAccess access, OperationDbContext db)
        : IQueryHandler<Query, RepositoryPreparationProfile>
    {
        public async Task<RepositoryPreparationProfile> Handle(Query query, CancellationToken ct)
        {
            if (user.UserId is not { } owner || profile.Current(owner) is not { } current
                || !await access.PermittedAsync(current.NodeId, ct))
                throw new OperationException(OperationCodes.PreparationForbidden);
            var enrollment = await access.EnrollmentAsync(current.NodeId, ct);
            var name = await db.Nodes.AsNoTracking().Where(n => n.Id == current.NodeId).Select(n => n.Name).SingleAsync(ct);
            return new(current.Revision, current.NodeId, name, enrollment?.Workspace.RepositoryFullName,
                enrollment?.Workspace.RepositoryId, enrollment?.Workspace.BaseRevision, NodeExecutionProtocol.EngineVersion, enrollment is not null);
        }
    }
}
