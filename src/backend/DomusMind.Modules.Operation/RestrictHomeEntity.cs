using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>A household manager restricts a known entity. In-flight reads recheck the changed connection revision before disclosure.</summary>
internal static class RestrictHomeEntity
{
    internal static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPut("/{homeId:guid}/entities/{entityId}/restriction",
            (Guid familyId, Guid homeId, string entityId, Body body, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, homeId, entityId,
                        body.Restricted, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(bool? Restricted, long? ExpectedRevision);
    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId, string EntityId, bool? Restricted,
        long? ExpectedRevision) : ICommand<Done>;

    internal sealed class Handler(HomeEntityChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            if (command.Restricted is not { } restricted || command.ExpectedRevision is not >= 0)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            var connection = await changes.LoadAsync(command.FamilyId, command.UserId, command.ConnectionId,
                command.EntityId, command.ExpectedRevision.Value, cancellationToken);
            connection.RestrictEntity(command.EntityId, restricted);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
