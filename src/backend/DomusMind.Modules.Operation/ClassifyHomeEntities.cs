using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>A manager classifies a selected group of newly discovered devices in one home revision.</summary>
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
            var room = command.Room?.Trim();
            var kind = command.Kind?.Trim();
            if (string.IsNullOrEmpty(room) || room.Length > ReadHome.MaxRoomAndHomeLength ||
                string.IsNullOrEmpty(kind) || kind.Length > ReadHome.MaxKindLength ||
                command.ExpectedRevision is not >= 0 ||
                command.EntityIds is not { Length: > 0 and <= MaximumBatchSize } ids ||
                ids.Any(id => string.IsNullOrWhiteSpace(id) || id.Length > 255) ||
                ids.Distinct(StringComparer.Ordinal).Count() != ids.Length)
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            var connection = await changes.LoadAsync(command.FamilyId, command.UserId, command.ConnectionId,
                cancellationToken);
            HomeEntityChanges.EnsureRevision(connection, command.ExpectedRevision.Value);
            var eligible = connection.Entities.Where(entity => entity.CanBatchClassify)
                .Select(entity => entity.EntityId).ToHashSet(StringComparer.Ordinal);
            if (!eligible.IsSupersetOf(ids))
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);

            foreach (var id in ids)
                connection.ClassifyEntity(id, room, kind, securityDevice: false);

            await changes.SaveAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
