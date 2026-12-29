using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Responsibilities.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Responsibilities;

internal static class AssignSecondaryOwner
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(AreaAccess.Route + "/{id:guid}/secondary-owners", async (Guid id, AssignSecondaryOwnerRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new Command(id, request.MemberId, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<AssignSecondaryOwnerResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound).Produces(StatusCodes.Status409Conflict)
          .Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(Guid ResponsibilityDomainId, Guid MemberId, Guid RequestedByUserId) : ICommand<AssignSecondaryOwnerResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService authorization, IHouseholdReader household) : ICommandHandler<Command, AssignSecondaryOwnerResponse>
    {
        public async Task<AssignSecondaryOwnerResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            var area = await AreaAccess.LoadActive(db, authorization, command.ResponsibilityDomainId,
                command.RequestedByUserId, "Responsibility domain was not found.", cancellationToken);
            await AreaAccess.RequirePerson(household, area.FamilyId.Value, command.MemberId, cancellationToken);
            if (area.PrimaryOwnerId?.Value == command.MemberId)
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, "The Owner of an Area is not also its Support.");
            try
            {
                area.AssignSecondaryOwner(MemberId.From(command.MemberId));
            }
            catch (InvalidOperationException ex)
            {
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.DuplicateSecondaryOwner, ex.Message);
            }
            await events.WriteAsync([area], cancellationToken);
            area.ClearDomainEvents();
            return new AssignSecondaryOwnerResponse(command.ResponsibilityDomainId, command.MemberId);
        }
    }
}
