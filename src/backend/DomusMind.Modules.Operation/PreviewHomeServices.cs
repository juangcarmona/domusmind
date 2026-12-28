using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Shows services advertised by one provider without changing operation verification or issuing an action.</summary>
internal static class PreviewHomeServices
{
    internal static void MapEndpoint(RouteGroupBuilder operators) =>
        operators.MapGet("/homes/{connectionId:guid}/compatible-services",
            (Guid connectionId, long expectedRevision, HttpContext context, IQueryDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    context.Response.Headers.CacheControl = "no-store";
                    return Results.Ok(await dispatcher.Dispatch(new Query(connectionId, expectedRevision), ct));
                }));

    internal sealed record Query(Guid ConnectionId, long ExpectedRevision) : IQuery<Response>;
    internal sealed record Response(bool Available, IReadOnlyList<string> Services);

    internal sealed class Handler(HomeOperatorChanges changes, OperationDbContext db, HomeAssistantReadTransport transport)
        : IQueryHandler<Query, Response>
    {
        public async Task<Response> Handle(Query query, CancellationToken cancellationToken)
        {
            var home = await changes.LoadAsync(query.ConnectionId, query.ExpectedRevision, cancellationToken);
            if (!home.Configured || !transport.IsConfigured(home.Id))
                throw new OperationException(OperationCodes.HomeConfigurationMissing);

            IReadOnlyList<string>? services;
            try { services = await transport.ListCompatibleServicesAsync(home.Id, cancellationToken); }
            catch (HttpRequestException) { services = null; }

            if (!await db.HomeAssistantConnections.AnyAsync(x => x.Id == home.Id && x.Revision == query.ExpectedRevision, cancellationToken))
                throw new OperationException(OperationCodes.HomeRevisionChanged);

            return new Response(services is not null, services ?? []);
        }
    }
}
