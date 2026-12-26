using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>A household manager classifies a known device or sensor without changing the connection's reviewed operations (BR-HOME-ACCESS).</summary>
internal static class ClassifyHomeEntity
{
    internal static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPut("/{homeId:guid}/entities/{entityId}/classification",
            (Guid familyId, Guid homeId, string entityId, Body body, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, homeId, entityId,
                        body.Room, body.Kind, body.SecurityDevice, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(string? Room, string? Kind, bool? SecurityDevice, long? ExpectedRevision);
    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId, string EntityId,
        string? Room, string? Kind, bool? SecurityDevice, long? ExpectedRevision) : ICommand<Done>;

    internal sealed class Handler(HomeEntityChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var room = command.Room?.Trim();
            var kind = command.Kind?.Trim();
            if (string.IsNullOrEmpty(room) || room.Length > ReadHome.MaxRoomAndHomeLength || string.IsNullOrEmpty(kind) || kind.Length > ReadHome.MaxKindLength
                || command.SecurityDevice is not { } securityDevice || command.ExpectedRevision is not >= 0)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            var connection = await changes.LoadAsync(command.FamilyId, command.UserId, command.ConnectionId,
                command.EntityId, command.ExpectedRevision.Value, cancellationToken);
            connection.ClassifyEntity(command.EntityId, room, kind, securityDevice);
            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
