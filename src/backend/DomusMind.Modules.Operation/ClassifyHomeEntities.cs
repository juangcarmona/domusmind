using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>A manager classifies a selected group of discovered devices in one home revision.</summary>
internal static class ClassifyHomeEntities
{
    internal const int MaximumBatchSize = 256;

    internal static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPut("/{homeId:guid}/entities/classification",
            (Guid familyId, Guid homeId, Body body, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, homeId, body.EntityIds,
                        body.Room, body.Kind, body.ExpectedRevision), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(string[]? EntityIds, string? Room, string? Kind, long? ExpectedRevision);
    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId, string[]? EntityIds,
        string? Room, string? Kind, long? ExpectedRevision) : ICommand<Done>;

    internal sealed class Handler(HomeEntityChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var room = Clean(command.Room);
            var kind = Clean(command.Kind);
            if (room is null && kind is null ||
                room?.Length > ReadHome.MaxRoomAndHomeLength || kind?.Length > ReadHome.MaxKindLength ||
                command.ExpectedRevision is not >= 0 ||
                command.EntityIds is not { Length: > 0 and <= MaximumBatchSize } ids ||
                ids.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 255) ||
                ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            var connection = await changes.LoadAsync(command.FamilyId, command.UserId, command.ConnectionId,
                cancellationToken);
            HomeEntityChanges.EnsureRevision(connection, command.ExpectedRevision.Value);
            var selected = ids.ToHashSet(StringComparer.Ordinal);
            var devices = connection.Entities.Where(entity => selected.Contains(entity.EntityId)).ToArray();
            if (devices.Length != ids.Length || devices.Any(entity => !entity.CanEditClassificationInBatch ||
                (kind is not null && entity.IsSecurity) || (room ?? entity.Room) is null || (kind ?? entity.Kind) is null))
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            foreach (var device in devices)
                connection.ClassifyEntity(device.EntityId, (room ?? device.Room)!, (kind ?? device.Kind)!, device.SecurityDevice);

            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }

        private static string? Clean(string? value) => string.IsNullOrWhiteSpace(value) ? null : value.Trim();
    }
}
