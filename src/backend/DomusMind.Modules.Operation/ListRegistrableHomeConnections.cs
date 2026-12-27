using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Lists private mappings ready to register, exposing only an opaque ID and an optional operator label.</summary>
internal static class ListRegistrableHomeConnections
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapGet("/homes/registrable", async (HttpContext context, IQueryDispatcher dispatcher, CancellationToken ct) =>
        {
            context.Response.Headers.CacheControl = "no-store";
            return Results.Ok(await dispatcher.Dispatch(new Query(), ct));
        });

    internal sealed record Query : IQuery<IReadOnlyList<MappingModel>>;
    internal sealed record MappingModel(Guid Id, string? Label);

    internal sealed class Handler(OperationDbContext db, HomeAssistantReadTransport transport)
        : IQueryHandler<Query, IReadOnlyList<MappingModel>>
    {
        public async Task<IReadOnlyList<MappingModel>> Handle(Query query, CancellationToken cancellationToken)
        {
            var registered = (await db.HomeAssistantConnections.AsNoTracking().Select(home => home.Id).ToListAsync(cancellationToken)).ToHashSet();
            return [.. transport.RegistrableMappings()
                .Where(mapping => !registered.Contains(mapping.Id))
                .OrderBy(mapping => mapping.Label, StringComparer.OrdinalIgnoreCase)
                .ThenBy(mapping => mapping.Id)
                .Select(mapping => new MappingModel(mapping.Id, mapping.Label))];
        }
    }
}
