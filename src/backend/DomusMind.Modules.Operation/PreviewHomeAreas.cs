using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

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
    internal sealed record Assignment(string EntityId, string Area);
    internal sealed record Response(long Revision, bool Available, IReadOnlyList<Assignment> Assignments, IReadOnlyList<string> Unmatched);

    internal sealed class Handler(OperationDbContext db, IHomeMembers members, HomeAssistantReadTransport transport,
        IHomeAreaPreviewAdapter areas) : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            await EnsureManagerAsync(query, cancellationToken);
            var home = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Operations).Include(x => x.Entities)
                .SingleOrDefaultAsync(x => x.Id == query.ConnectionId && x.AssignedFamilyId == query.FamilyId, cancellationToken)
                ?? throw new OperationException(OperationCodes.HomeNotFound);
            if (home.Revision != query.ExpectedRevision)
                throw new OperationException(OperationCodes.HomeRevisionChanged);
            if (!home.Configured || !home.Enabled || !transport.IsConfigured(home.Id))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);
            if (!home.Operations.Any(x => x is { Key: ReviewHomeAreas.Operation, Authorized: true,
                ObservedDefinitionHash: ReviewHomeAreas.Definition, ReviewedDefinitionHash: ReviewHomeAreas.Definition }))
                throw new OperationException(OperationCodes.ReviewDoesNotMatchDefinition);

            var candidates = home.Entities.Where(x => x.Present && !x.Restricted && !x.Classified)
                .Select(x => x.EntityId).ToHashSet(StringComparer.Ordinal);
            if (candidates.Count == 0)
                return new Response(home.Revision, true, [], []);

            IReadOnlyDictionary<string, string>? suggestions;
            try { suggestions = await areas.ListAreaAssignmentsAsync(home.Id, candidates, cancellationToken); }
            catch (HttpRequestException) { suggestions = null; }

            await EnsureManagerAsync(query, cancellationToken);
            if (!await db.HomeAssistantConnections.AnyAsync(x => x.Id == home.Id &&
                x.AssignedFamilyId == query.FamilyId && x.Revision == home.Revision, cancellationToken))
                throw new OperationException(OperationCodes.HomeRevisionChanged);
            if (!transport.IsConfigured(home.Id))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);
            if (suggestions is null)
                return new Response(home.Revision, false, [], []);

            var ids = candidates.Order(StringComparer.Ordinal).ToArray();
            return new Response(home.Revision, true,
                [.. ids.Where(suggestions.ContainsKey).Select(id => new Assignment(id, suggestions[id]))],
                [.. ids.Where(id => !suggestions.ContainsKey(id))]);
        }

        private async Task EnsureManagerAsync(Query query, CancellationToken cancellationToken)
        {
            if (await members.FindLinkedAsync(query.FamilyId, query.UserId, cancellationToken) is not { IsManager: true })
                throw new OperationException(OperationCodes.NotAManager);
        }
    }
}
