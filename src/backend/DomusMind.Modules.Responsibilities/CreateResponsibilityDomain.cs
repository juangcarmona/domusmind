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
                    new Command(request.Name, request.FamilyId, currentUser.UserId.Value, request.Color,
                        request.PrimaryOwnerId, request.SecondaryOwnerIds), ct);
                return Results.Created($"{AreaAccess.Route}/{response.ResponsibilityDomainId}", response);
            }
            catch (ResponsibilitiesException ex) { return AreaAccess.Error(ex); }
        }).Produces<CreateResponsibilityDomainResponse>(StatusCodes.Status201Created)
          .Produces(StatusCodes.Status400BadRequest).Produces(StatusCodes.Status403Forbidden)
          .RequireAuthorization().WithTags(AreaAccess.Tag);
    }

    internal sealed record Command(string Name, Guid FamilyId, Guid RequestedByUserId, string? Color = null,
        Guid? PrimaryOwnerId = null, IReadOnlyCollection<Guid>? SecondaryOwnerIds = null)
        : ICommand<CreateResponsibilityDomainResponse>;

    internal sealed class Handler(ResponsibilitiesDbContext db, IEventLogWriter events,
        IFamilyAuthorizationService authorization, IHouseholdReader household) : ICommandHandler<Command, CreateResponsibilityDomainResponse>
    {
        public async Task<CreateResponsibilityDomainResponse> Handle(Command command, CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, "Responsibility domain name is required.");
            await AreaAccess.RequireFamily(authorization, command.RequestedByUserId, command.FamilyId, cancellationToken);

            var id = ResponsibilityDomainId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var actor = await household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;
            Guid[] support = [.. command.SecondaryOwnerIds ?? []];
            foreach (var person in command.PrimaryOwnerId is { } primary ? [primary, .. support] : support)
                await AreaAccess.RequirePerson(household, command.FamilyId, person, cancellationToken);

            ResponsibilityDomain area;
            try
            {
                area = ResponsibilityDomain.Create(id, familyId, ResponsibilityAreaName.Create(command.Name), HexColor.From(command.Color ?? "#6A4C93"), now, actor.Id);
                if (command.PrimaryOwnerId is { } owner) area.AssignPrimaryOwner(MemberId.From(owner));
                foreach (var person in support) area.AssignSecondaryOwner(MemberId.From(person));
            }
            catch (Exception ex) when (ex is ArgumentException or InvalidOperationException)
            {
                throw new ResponsibilitiesException(ResponsibilitiesErrorCode.InvalidInput, ex.Message);
            }

            db.Areas.Add(area);
            await events.WriteAsync([area], cancellationToken);
            area.ClearDomainEvents();
            return new CreateResponsibilityDomainResponse(id.Value, familyId.Value, area.Name.Value, area.Color.Value, now);
        }
    }
}
