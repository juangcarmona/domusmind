using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// A household manager opens a home to the family after seeing the disclosure (BR-HOME-ACCESS). The request carries the
/// disclosure revision the manager saw; an older text is refused so the consent always matches what was shown.
/// </summary>
internal static class OpenHome
{
    public static void MapEndpoint(RouteGroupBuilder homes) =>
        homes.MapPost("/{homeId:guid}/open", (Guid familyId, Guid homeId, OpenBody body, ICurrentUser user, ICommandDispatcher dispatcher, CancellationToken cancellationToken) =>
            OperationHttp.Run(async () =>
            {
                await dispatcher.Dispatch(new Command(familyId, user.UserId ?? Guid.Empty, homeId, body.DisclosureRevision), cancellationToken);
                return Results.NoContent();
            }));

    internal sealed record OpenBody(string DisclosureRevision);

    internal sealed record Command(Guid FamilyId, Guid UserId, Guid ConnectionId, string DisclosureRevision) : ICommand<Done>;

    internal sealed class Handler(OperationDbContext db, IHomeMembers members, TimeProvider time) : ICommandHandler<Command, Done>
    {
        public async Task<Done> Handle(Command command, CancellationToken cancellationToken)
        {
            var member = await members.FindLinkedAsync(command.FamilyId, command.UserId, cancellationToken);
            if (member is not { IsManager: true }) throw new OperationException(OperationCodes.NotAManager);
            if (!string.Equals(command.DisclosureRevision, HomeDisclosure.Revision, StringComparison.Ordinal))
                throw new OperationException(OperationCodes.DisclosureNotAcknowledged);

            var connection = await db.HomeAssistantConnections.SingleOrDefaultAsync(x => x.Id == command.ConnectionId, cancellationToken);
            if (connection is null || connection.AssignedFamilyId != command.FamilyId)
                throw new OperationException(OperationCodes.HomeNotFound);

            connection.OpenToFamily(command.FamilyId, member.MemberId, time.GetUtcNow(), command.DisclosureRevision);
            await db.SaveChangesAsync(cancellationToken);
            return Done.Instance;
        }
    }
}
