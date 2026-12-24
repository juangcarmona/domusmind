using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Edits a decision or result its session owns. The edit is a new proposal; nothing accepted survives it.</summary>
internal static class EditMemory
{
    public const string AgentPath = "/api/agent/memory/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut(AgentPath, async (Guid id, EditMemoryRequest body, ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), id, body.Body), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<MemoryView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    internal sealed record Command(WorkTokenSubject? Work, Guid Id, string Body) : ICommand<Outcome<MemoryView>>;

    internal sealed class Handler(MemoryActorResolver actors, MemoryEntries entries) : ICommandHandler<Command, Outcome<MemoryView>>
    {
        public async Task<Outcome<MemoryView>> Handle(Command command, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(command.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => entries.EditAsync(actor, command.Id, command.Body, cancellationToken))
                : OutcomeHttp.NoActor<MemoryView>();
    }
}
