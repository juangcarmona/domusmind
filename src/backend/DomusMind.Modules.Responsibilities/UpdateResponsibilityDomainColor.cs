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

internal static class UpdateResponsibilityDomainColor
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPatch(AreaAccess.Route + "/{id:guid}/color", async (Guid id, UpdateResponsibilityDomainColorRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new Command(id, request.Color, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<UpdateResponsibilityDomainColorResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status404NotFound)
          .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(Guid ResponsibilityDomainId, string Color, Guid RequestedByUserId)
        : ICommand<UpdateResponsibilityDomainColorResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IFamilyAuthorizationService authorization)
        : ICommandHandler<Command, UpdateResponsibilityDomainColorResponse>
    {
        public async Task<UpdateResponsibilityDomainColorResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            var area = await AreaAccess.LoadActive(db, authorization, command.ResponsibilityDomainId,
                command.RequestedByUserId, "Responsibility domain was not found.", cancellationToken);
            try
            {
                area.Repaint(HexColor.From(command.Color));
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, ex.Message);
            }
            await db.SaveChangesAsync(cancellationToken);
            return new UpdateResponsibilityDomainColorResponse(area.Id.Value, area.Color.Value);
        }
    }
}
