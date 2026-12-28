using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Operation;

/// <summary>Saves only the unseen rooms from the manager's current approved preview.</summary>
internal static class SaveSuggestedHomeRooms
{
    internal static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPut("/{connectionId:guid}/suggested-rooms",
            (Guid familyId, Guid connectionId, Body body, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken ct) =>
                OperationHttp.Run(async () =>
                {
                    await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, connectionId,
                        body.ExpectedRevision, body.Fingerprint), ct);
                    return Results.NoContent();
                }));

    internal sealed record Body(long? ExpectedRevision, string? Fingerprint);
    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId, long? ExpectedRevision, string? Fingerprint) : ICommand<Done>;

    internal sealed class Handler(HomeAreaSuggestionsReader suggestions, HomeEntityChanges changes) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken ct)
        {
            if (command.ExpectedRevision is not >= 0 || command.Fingerprint is not { Length: 64 })
                throw new OperationException(OperationCodes.HomeEntityChangeInvalid);
            var preview = await suggestions.ReadAsync(command.FamilyId, command.UserId, command.ConnectionId,
                command.ExpectedRevision.Value, includeDisplayLabels: false, ct);
            if (!preview.Available)
                throw new OperationException(OperationCodes.HomeAreaSuggestionsUnavailable);
            if (!string.Equals(preview.Fingerprint, command.Fingerprint, StringComparison.Ordinal))
                throw new OperationException(OperationCodes.HomeRevisionChanged);

            var home = await changes.LoadAsync(command.FamilyId, command.UserId, command.ConnectionId, ct);
            HomeEntityChanges.EnsureRevision(home, preview.Revision);
            home.SaveSuggestedRooms(preview.Assignments.Where(assignment => assignment.CanSaveRoom)
                .ToDictionary(assignment => assignment.EntityId, assignment => assignment.Area, StringComparer.Ordinal));
            await changes.SaveAsync(ct);
            return Done.Instance;
        }
    }
}
