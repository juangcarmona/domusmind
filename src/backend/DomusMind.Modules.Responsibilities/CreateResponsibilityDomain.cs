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

namespace DomusMind.Modules.Responsibilities;

internal static class CreateResponsibilityDomain
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost(AreaAccess.Route, async (CreateResponsibilityDomainRequest request,
            ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var response = await commands.Dispatch(
                    new Command(request.Name, request.FamilyId, currentUser.UserId.Value), ct);
                return Results.Created($"{AreaAccess.Route}/{response.ResponsibilityDomainId}", response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<CreateResponsibilityDomainResponse>(StatusCodes.Status201Created)
          .Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status403Forbidden)
          .RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(string Name, Guid FamilyId, Guid RequestedByUserId)
        : ICommand<CreateResponsibilityDomainResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService authorization) : ICommandHandler<Command, CreateResponsibilityDomainResponse>
    {
        public async Task<CreateResponsibilityDomainResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, "Responsibility domain name is required.");
            await AreaAccess.RequireFamily(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);

            var id = ResponsibilityDomainId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var name = ResponsibilityAreaName.Create(command.Name);
            var color = HexColor.From("#6A4C93");
            var now = DateTime.UtcNow;
            var area = ResponsibilityDomain.Create(id, familyId, name, color, now);
            db.Areas.Add(area);
            await events.WriteAsync([area], cancellationToken);
            area.ClearDomainEvents();
            return new CreateResponsibilityDomainResponse(id.Value, familyId.Value, name.Value, color.Value, now);
        }
    }
}
