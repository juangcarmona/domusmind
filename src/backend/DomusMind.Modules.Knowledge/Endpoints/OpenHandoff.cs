using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Handoffs;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Opens a handoff as its named recipient: every listed entry, or a report that it is incomplete with no entry shown.</summary>
internal static class OpenHandoff
{
    public const string AgentPath = "/api/agent/handoffs/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapGet(AgentPath, async (Guid id, ClaimsPrincipal user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(AgentWorkAccess.SubjectOf(user), id), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<HandoffOpening>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Query(WorkTokenSubject? Work, Guid Id) : IQuery<Outcome<HandoffOpening>>;

    internal sealed class Handler(MemoryActorResolver actors, HandoffReceiver receiver) : IQueryHandler<Query, Outcome<HandoffOpening>>
    {
        public async Task<Outcome<HandoffOpening>> Handle(Query query, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(query.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => receiver.OpenAsync(actor, query.Id, cancellationToken))
                : OutcomeHttp.NoActor<HandoffOpening>();
    }
}
