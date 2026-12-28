using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>A household manager closes the home: the family loses every read and use before the next one (BR-CONFIGURED-IS-NOT-AUTHORIZED).</summary>
internal static class CloseHome
{
    public static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPost("/{homeId:guid}/close", (Guid familyId, Guid homeId, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, homeId), cancellationToken);
                return Results.NoContent();
            }));

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, IHomeMembers members) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var member = await members.FindLinkedAsync(command.FamilyId, command.UserId, cancellationToken);
            if (member is not { IsManager: true }) throw new OperationException(OperationCodes.NotAManager);

            var connection = await db.HomeAssistantConnections.SingleOrDefaultAsync(x => x.Id == command.ConnectionId && x.AssignedFamilyId == command.FamilyId && x.OpenedFamilyId == command.FamilyId, cancellationToken)
                ?? throw new OperationException(OperationCodes.HomeNotFound);
            connection.CloseToFamily();
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
