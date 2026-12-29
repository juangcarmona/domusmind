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

internal static class RestoreResponsibilityDomain
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(AreaAccess.Route + "/{id:guid}/restore", async (Guid id, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(new Command(id, currentUser.UserId.Value), ct);
                return Results.Ok(response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<RestoreResponsibilityDomainResponse>(StatusCodes.Status200OK).Produces(StatusCodes.Status404NotFound)
          .Produces(StatusCodes.Status409Conflict).Produces(StatusCodes.Status403Forbidden).RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(Guid ResponsibilityDomainId, Guid RequestedByUserId)
        : ICommand<RestoreResponsibilityDomainResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService authorization) : ICommandHandler<Command, RestoreResponsibilityDomainResponse>
    {
        public async Task<RestoreResponsibilityDomainResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            var area = await AreaAccess.Load(db, authorization, command.ResponsibilityDomainId,
                command.RequestedByUserId, "Area was not found.", cancellationToken);
            if (!area.IsArchived)
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.NotArchived, "Area is not archived.");

            area.Restore();
            await events.WriteAsync([area], cancellationToken);
            area.ClearDomainEvents();
            return new RestoreResponsibilityDomainResponse(area.Id.Value);
        }
    }
}
