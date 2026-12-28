using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Records one memory entry for the agent session of the live work claim (FR-AGENT-MEMORY). Members do not write agent memory.</summary>
internal static class RecordMemory
{
    public const string AgentPath = "/api/agent/memory";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(AgentPath, async (RecordMemoryRequest body, ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), body), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<MemoryView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    internal sealed record Command(WorkTokenSubject? Work, RecordMemoryRequest Request) : ICommand<Outcome<MemoryView>>;

    internal sealed class Handler(MemoryActorResolver actors, MemoryEntries entries) : ICommandHandler<Command, Outcome<MemoryView>>
    {
        public async Task<Outcome<MemoryView>> Handle(Command command, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(command.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => entries.RecordAsync(actor, command.Request, cancellationToken))
                : OutcomeHttp.NoActor<MemoryView>();
    }
}
