using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Lists the memory the caller may read, without a model. Entries to be checked again are listed without their text.</summary>
internal static class ListMemory
{
    public const string WebPath = "/api/knowledge/memory";
    public const string AgentPath = "/api/agent/memory";

    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapGet(WebPath, async (string? type, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(null, type), cancellationToken)).ToHttp(false, Results.Ok))
            .RequireAuthorization()
            .WithTags("Knowledge")
            .Produces<IReadOnlyList<MemoryView>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        routes.MapGet(AgentPath, async (string? type, ClaimsPrincipal user, IQueryDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Query(AgentWorkAccess.SubjectOf(user), type), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<IReadOnlyList<MemoryView>>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict);
    }

    internal sealed record Query(WorkTokenSubject? Work, string? Type) : IQuery<Outcome<IReadOnlyList<MemoryView>>>;

    internal sealed class Handler(MemoryActorResolver actors, MemoryReader reader) : IQueryHandler<Query, Outcome<IReadOnlyList<MemoryView>>>
    {
        public async Task<Outcome<IReadOnlyList<MemoryView>>> Handle(Query query, CancellationToken cancellationToken)
        {
            if (await actors.ResolveAsync(query.Work, cancellationToken) is not { } actor) return OutcomeHttp.NoActor<IReadOnlyList<MemoryView>>();
            if (query.Type is not null && !MemoryTypes.All.Contains(query.Type))
                return Outcome<IReadOnlyList<MemoryView>>.Fail(Failure.Invalid, "memory.type_unknown");
            return await OutcomeHttp.WhenOpen(async () => Outcome<IReadOnlyList<MemoryView>>.Ok(await reader.ListAsync(actor, query.Type, cancellationToken)));
        }
    }
}
