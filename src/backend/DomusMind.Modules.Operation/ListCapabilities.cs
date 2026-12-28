using DomusMind.Application.Abstractions.Messaging;
using Microsoft.AspNetCore.Routing;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Builder;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal sealed record CapabilitySummary(string Id, string Kind, int Version, string DefinitionHash, string[] ArgumentNames);

/// <summary>Lists the closed catalogue with the definition hash the operator reviews before granting.</summary>
internal static class ListCapabilities
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapGet("/capabilities", async (IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
            Results.Ok(await dispatcher.Dispatch(new Query(), cancellationToken)));

    internal sealed record Query : IQuery<Response>;

    internal sealed record Response(IReadOnlyList<CapabilitySummary> Capabilities);

    internal sealed class Handler(OperationDbContext db) : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var rows = await db.Capabilities.AsNoTracking().OrderBy(c => c.Id).ToListAsync(cancellationToken);
            return new Response(rows
                .Select(c => new CapabilitySummary(
                    c.Id, c.Kind.ToString(), c.Version, c.DefinitionHash, [.. DomusMind.Node.Protocol.NodeCatalogue.ArgumentNames(c.Id)]))
                .ToList());
        }
    }
}
