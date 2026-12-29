using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Responsibilities;

internal static class RemoveSecondaryOwner
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete(AreaAccess.Route + "/{id:guid}/secondary-owners/{memberId:guid}", async (Guid id, Guid memberId, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new Command(id, memberId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<RemoveSecondaryOwnerResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status404NotFound)
          .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(Guid ResponsibilityDomainId, Guid MemberId, Guid RequestedByUserId) : ICommand<RemoveSecondaryOwnerResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IFamilyAuthorizationService authorization) : ICommandHandler<Command, RemoveSecondaryOwnerResponse>
    {
        public async Task<RemoveSecondaryOwnerResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            var area = await AreaAccess.LoadActive(db, authorization, command.ResponsibilityDomainId,
                command.RequestedByUserId, "Responsibility domain was not found.", cancellationToken);
            area.RemoveSecondaryOwner(MemberId.From(command.MemberId));
            await db.SaveChangesAsync(cancellationToken);
            return new RemoveSecondaryOwnerResponse(area.Id.Value, command.MemberId);
        }
    }
}
