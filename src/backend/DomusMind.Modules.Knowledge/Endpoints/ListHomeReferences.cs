using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.RememberedFacts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

internal static class ListHomeReferences
{
    internal const string Path = "/api/knowledge/home-references";

    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet(Path, async (ICurrentUser user, IUserFamilyAccessReader households, IQueryDispatcher dispatcher, CancellationToken ct) =>
            {
                if (user.UserId is not { } account) return Results.Unauthorized();
                if (await households.GetFamilyIdForUserAsync(account, ct) is not { } family) return Results.StatusCode(403);
                return await dispatcher.Dispatch(new Query(family, account), ct) is { } facts
                    ? Results.Ok(facts)
                    : Results.StatusCode(503);
            })
            .RequireAuthorization().WithTags("Knowledge").Produces<IReadOnlyList<RememberedHomeReferenceView>>()
            .Produces(401).Produces(403).Produces(503);

    internal sealed record Query(Guid Family, Guid Account) : IQuery<IReadOnlyList<RememberedHomeReferenceView>?>;

    internal sealed class Handler(HomeReferenceFacts facts) : IQueryHandler<Query, IReadOnlyList<RememberedHomeReferenceView>?>
    {
        public Task<IReadOnlyList<RememberedHomeReferenceView>?> Handle(Query query, CancellationToken ct) =>
            facts.ListAsync(query.Family, query.Account, ct);
    }
}
