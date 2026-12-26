using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// Lists the homes a household manager can open or has opened, with the disclosure they must read first and the known
/// sensors and devices of each home (BR-HOME-ACCESS). A home opened to another household is not listed.
/// </summary>
internal static class ListHomes
{
    public static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapGet("/", (Guid familyId, ICurrentUser user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
                Results.Ok(await dispatcher.Dispatch(new Query(familyId, user.UserId ?? Guid.Empty), cancellationToken))));

    internal sealed record Query(Guid FamilyId, Guid UserId) : IQuery<Response>;

    internal sealed record DisclosureModel(string Revision, IReadOnlyList<string> Statements);

    internal sealed record EntityModel(string EntityId, string? Room, string? Kind, bool Classified, bool Restricted, bool SecurityDevice, bool Readable, string? Reason);

    internal sealed record HomeModel(Guid Id, string Name, bool OpenedToFamily, long Revision, IReadOnlyList<EntityModel> Entities);

    internal sealed record Response(DisclosureModel Disclosure, IReadOnlyList<HomeModel> Homes);

    internal sealed class Handler(OperationDbContext db, IHomeMembers members) : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var member = await members.FindLinkedAsync(query.FamilyId, query.UserId, cancellationToken);
            if (member is not { IsManager: true }) throw new OperationException(OperationCodes.NotAManager);

            var connections = await db.HomeAssistantConnections.AsNoTracking().Include(x => x.Entities).Include(x => x.Operations)
                .Where(x => x.AssignedFamilyId == query.FamilyId).OrderBy(x => x.Name).ToListAsync(cancellationToken);
            var homes = connections.Select(c => new HomeModel(c.Id, c.Name, c.OpenedToFamily, c.Revision, [.. c.Coverage.Join(c.Entities, k => k.EntityId, e => e.EntityId,
                (k, e) => new EntityModel(e.EntityId, e.Room, e.Kind, e.Classified, e.Restricted, e.IsSecurity, k.Readable, k.Reason))])).ToArray();
            return new Response(new DisclosureModel(HomeDisclosure.Revision, HomeDisclosure.Statements), homes);
        }
    }
}
