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

/// <summary>Confirms that the recipient received one exact version. It stores a receipt only: nothing is approved and no work is performed.</summary>
internal static class AcknowledgeHandoff
{
    public const string AgentPath = "/api/agent/handoffs/{id:guid}/acknowledge";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(AgentPath, async (Guid id, AcknowledgeHandoffRequest body, ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), id, body.Version), cancellationToken)).ToHttp(true, _ => Results.NoContent()))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(WorkTokenSubject? Work, Guid Id, int Version) : ICommand<Outcome<bool>>;

    internal sealed class Handler(MemoryActorResolver actors, HandoffReceiver receiver) : ICommandHandler<Command, Outcome<bool>>
    {
        public async Task<Outcome<bool>> Handle(Command command, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(command.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => receiver.AcknowledgeAsync(actor, command.Id, command.Version, cancellationToken))
                : OutcomeHttp.NoActor<bool>();
    }
}
