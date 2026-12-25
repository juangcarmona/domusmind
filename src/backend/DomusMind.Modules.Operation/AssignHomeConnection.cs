using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>The platform operator assigns a configured home connection to one household (BR-HOME-ACCESS).</summary>
internal static class AssignHomeConnection
{
    public static void MapEndpoint(RouteGroupBuilder operatorGroup) =>
        operatorGroup.MapPut("/homes/{connectionId:guid}/assignment", (Guid connectionId, Body body, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(connectionId, body.FamilyId), cancellationToken);
                return Results.NoContent();
            }));

    internal sealed record Body(Guid FamilyId);
    internal sealed record Command(Guid ConnectionId, Guid FamilyId) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            if (command.ConnectionId == Guid.Empty || command.FamilyId == Guid.Empty)
                throw new OperationException(OperationCodes.HomeNotFound);
            var connection = await db.HomeAssistantConnections.SingleOrDefaultAsync(x => x.Id == command.ConnectionId && x.Configured, cancellationToken)
                ?? throw new OperationException(OperationCodes.HomeNotFound);
            if (connection.AssignedFamilyId is { } assigned && assigned != command.FamilyId)
                throw new OperationException(OperationCodes.HomeAlreadyAssigned);
            if (connection.AssignedFamilyId is null)
            {
                connection.AssignToFamily(command.FamilyId);
                await db.SaveChangesAsync(cancellationToken);
            }
            return Done.Instance;
        }
    }
}
