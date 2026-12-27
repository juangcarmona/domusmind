using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

// Returns suggestions only for presently discovered entities that still need classification.
internal static class PreviewHomeAreas
{
    internal static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapGet("/{connectionId:guid}/area-preview",
            (Guid familyId, Guid connectionId, long expectedRevision, HttpContext context,
                ICurrentUser user, IQueryDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return Results.Ok(await dispatcher.Dispatch(new Query(familyId, user.UserId ?? Guid.Empty,
                        connectionId, expectedRevision), ct));
                }));

    internal sealed record Query(Guid FamilyId, Guid UserId, Guid ConnectionId, long ExpectedRevision) : IQuery<Response>;
    internal sealed record Assignment(string EntityId, string Area, bool CanSaveRoom = false, HomeAreaLabels? Display = null);
    internal sealed record Response(long Revision, bool Available, IReadOnlyList<Assignment> Assignments,
        IReadOnlyList<string> Unmatched, string? Fingerprint);

    internal sealed class Handler(HomeAreaSuggestionsReader suggestions) : IQueryHandler<Query, Response>
    {
        public Task<Response> Handle(Query query, CancellationToken cancellationToken) =>
            suggestions.ReadAsync(query.FamilyId, query.UserId, query.ConnectionId, query.ExpectedRevision, includeDisplayLabels: true, cancellationToken);
    }
}
