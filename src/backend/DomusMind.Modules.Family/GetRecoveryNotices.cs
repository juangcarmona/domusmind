using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.Extensions.Configuration;

namespace DomusMind.Modules.Family;

internal static class GetRecoveryNotices
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet("/api/access/recovery-notices", async (IConfiguration configuration, HttpContext context,
            ICurrentUser user, IQueryDispatcher queries, CancellationToken ct) =>
        {
            if (configuration["Authentication:Mode"] != "oidc-bff") return Results.NotFound();
            if (user.UserId is not { } id) return Results.Unauthorized();
            context.Response.Headers.CacheControl = "no-store";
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
