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

/// <summary>Corrects a sealed handoff as its sender. The result is a new version that the recipient must receive again.</summary>
internal static class CorrectHandoff
{
    public const string AgentPath = "/api/agent/handoffs/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPut(AgentPath, async (Guid id, CorrectHandoffRequest body, ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), id, body), cancellationToken)).ToHttp(true, Results.Ok))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces<HandoffSealed>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable);

    internal sealed record Command(WorkTokenSubject? Work, Guid Id, CorrectHandoffRequest Request) : ICommand<Outcome<HandoffSealed>>;

    internal sealed class Handler(MemoryActorResolver actors, HandoffSender sender) : ICommandHandler<Command, Outcome<HandoffSealed>>
    {
        public async Task<Outcome<HandoffSealed>> Handle(Command command, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(command.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => sender.CorrectAsync(actor, command.Id, command.Request, cancellationToken))
                : OutcomeHttp.NoActor<HandoffSealed>();
    }
}
