using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Knowledge.Contracts;
using DomusMind.Modules.Knowledge.Memory;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Knowledge.Endpoints;

/// <summary>
/// A signed-in member with authority accepts one exact version of a decision or result. There is no agent route: an agent can never
/// accept what it or another agent proposed (BR-MEMORY-IS-NOT-AUTHORITY).
/// </summary>
internal static class AcceptMemory
{
    public const string WebPath = "/api/knowledge/memory/{id:guid}/accept";

    public static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost(WebPath, async (Guid id, AcceptMemoryRequest body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id, body.Version), cancellationToken)).ToHttp(false, Results.Ok))
            .RequireAuthorization()
            .WithTags("Knowledge")
            .Produces<MemoryView>(StatusCodes.Status200OK)
            .Produces(StatusCodes.Status400BadRequest)
            .Produces(StatusCodes.Status401Unauthorized)
            .Produces(StatusCodes.Status503ServiceUnavailable)
            .Produces(StatusCodes.Status403Forbidden)
            .Produces(StatusCodes.Status404NotFound)
            .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(Guid Id, int Version) : ICommand<Outcome<MemoryView>>;

    internal sealed class Handler(ICurrentUser currentUser, MemoryEntries entries) : ICommandHandler<Command, Outcome<MemoryView>>
    {
        public async Task<Outcome<MemoryView>> Handle(Command command, CancellationToken cancellationToken) =>
            currentUser.UserId is { } member
                ? await OutcomeHttp.WhenOpen(() => entries.AcceptAsync(member, command.Id, command.Version, cancellationToken))
                : OutcomeHttp.NoActor<MemoryView>();
    }
}
