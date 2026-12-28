using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Platform.Triggers;

/// <summary>
/// Grants or revokes, one by one, the right to read the source, to run the job and to publish its result. A field left out is
/// left as it is. Revocation applies to the next occurrence and to an unfinished one before its result is used.
/// </summary>
internal static class SetTriggerGrants
{
    public static void MapEndpoint(RouteGroupBuilder group) =>
        group.MapPost("/{id:guid}/grants", async (Guid id, GrantChange body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
                (await dispatcher.Dispatch(new Command(id, body.Source, body.Execution, body.Publication), cancellationToken)).ToHttp(_ => Results.NoContent()))
            .Produces(StatusCodes.Status204NoContent)
            .Produces(StatusCodes.Status404NotFound);

    internal sealed record Command(Guid Id, bool? Source, bool? Execution, bool? Publication) : ICommand<CallResult<bool>>;

    internal sealed class Handler(ITriggerCallers callers, PlatformDbContext db, TimeProvider clock) : ICommandHandler<Command, CallResult<bool>>
    {
        public Task<CallResult<bool>> Handle(Command command, CancellationToken cancellationToken) =>
            TriggerMutation.ApplyAsync(callers, db, command.Id,
                trigger => trigger.SetGrants(command.Source, command.Execution, command.Publication, clock.GetUtcNow()), cancellationToken);
    }
}

internal sealed record GrantChange(bool? Source, bool? Execution, bool? Publication);
