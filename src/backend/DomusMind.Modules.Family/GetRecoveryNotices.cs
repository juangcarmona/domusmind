using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Family;

internal static class GetRecoveryNotices
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/access/recovery-notices", async (ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (user.UserId is not { } id) return Results.Unauthorized();
            return Results.Ok(await queries.Dispatch(new Query(id), ct));
        }).RequireAuthorization().WithTags("Families").Produces<RecoveryMessage[]>();
    }

    internal sealed record Query(Guid UserId) : IQuery<IReadOnlyList<RecoveryMessage>>;

    internal sealed class Handler(IExternalIdentityAccess access) : IQueryHandler<Query, IReadOnlyList<RecoveryMessage>>
    {
        public Task<IReadOnlyList<RecoveryMessage>> Handle(Query query, CancellationToken cancellationToken) =>
            access.NoticesAsync(query.UserId, cancellationToken);
    }
}
