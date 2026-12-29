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

internal static class RenameResponsibilityDomain
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPatch(AreaAccess.Route + "/{id:guid}/rename", async (Guid id, RenameResponsibilityDomainRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new Command(id, request.Name, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<RenameResponsibilityDomainResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound)
          .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(Guid ResponsibilityDomainId, string Name, Guid RequestedByUserId)
        : ICommand<RenameResponsibilityDomainResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IFamilyAuthorizationService authorization)
        : ICommandHandler<Command, RenameResponsibilityDomainResponse>
    {
        public async Task<RenameResponsibilityDomainResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, "Area name is required.");
            var area = await AreaAccess.LoadActive(db, authorization, command.ResponsibilityDomainId,
                command.RequestedByUserId, "Responsibility domain was not found.", cancellationToken);
            try
            {
                area.Rename(ResponsibilityAreaName.Create(command.Name));
            }
            catch (ArgumentException ex)
            {
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, ex.Message);
            }
            await db.SaveChangesAsync(cancellationToken);
            return new RenameResponsibilityDomainResponse(area.Id.Value, area.Name.Value);
        }
    }
}
