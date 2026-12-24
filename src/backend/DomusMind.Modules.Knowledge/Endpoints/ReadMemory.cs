using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Reads one entry directly, without a model. An entry the caller may not read, or that expired, does not exist for the caller.</summary>
internal static class ReadMemory
{
    public const string WebPath = "/api/knowledge/memory/{id:guid}";
    public const string AgentPath = "/api/agent/memory/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(WebPath, async (Guid id, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(null, id), cancellationToken)).ToHttp(false, Results.Ok))
            .RequireAuthorization()
            .WithTags("Knowledge")
            .Produces<MemoryView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status404NotFound);

        routes.MapGet(AgentPath, async (Guid id, ClaimsPrincipal user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(AgentWorkAccess.SubjectOf(user), id), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<MemoryView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);
    }

    internal sealed record Query(WorkTokenSubject? Work, Guid Id) : IQuery<Outcome<MemoryView>>;

    internal sealed class Handler(MemoryActorResolver actors, MemoryReader reader) : IQueryHandler<Query, Outcome<MemoryView>>
    {
        public async Task<Outcome<MemoryView>> Handle(Query query, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(query.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => reader.ReadAsync(actor, query.Id, cancellationToken))
                : OutcomeHttp.NoActor<MemoryView>();
    }
}
