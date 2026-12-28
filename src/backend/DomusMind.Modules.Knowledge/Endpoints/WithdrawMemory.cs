using System.Security.Claims;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Knowledge.Memory;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>Removes an entry. Its owner may; a member may remove any entry they can read, so memory stays removable (FR-AGENT-MEMORY).</summary>
internal static class WithdrawMemory
{
    public const string WebPath = "/api/knowledge/memory/{id:guid}";
    public const string AgentPath = "/api/agent/memory/{id:guid}";

    public static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete(WebPath, async (Guid id, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(null, id), cancellationToken)).ToHttp(false, _ => Results.NoContent()))
            .RequireAuthorization()
            .WithTags("Knowledge")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status503ServiceUnavailable);

        routes.MapDelete(AgentPath, async (Guid id, ClaimsPrincipal user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(AgentWorkAccess.SubjectOf(user), id), cancellationToken)).ToHttp(true, _ => Results.NoContent()))
            .RequireAuthorization(AgentWorkAccess.Policy)
            .WithTags("Agent host")
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict)
            .Produces(StatusCodes.Status503ServiceUnavailable);
    }

    internal sealed record Command(WorkTokenSubject? Work, Guid Id) : ICommand<Outcome<bool>>;

    internal sealed class Handler(MemoryActorResolver actors, MemoryEntries entries) : ICommandHandler<Command, Outcome<bool>>
    {
        public async Task<Outcome<bool>> Handle(Command command, CancellationToken cancellationToken) =>
            await actors.ResolveAsync(command.Work, cancellationToken) is { } actor
                ? await OutcomeHttp.WhenOpen(() => entries.WithdrawAsync(actor, command.Id, cancellationToken))
                : OutcomeHttp.NoActor<bool>();
    }
}
