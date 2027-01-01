using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;
using System.Text.RegularExpressions;

namespace DomusMind.Modules.Lists;

internal static class UpdateList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}", async (Guid listId, UpdateListRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, request.Name, request.AreaId, request.ClearArea, request.LinkedPlanId, request.ClearLinkedPlan, request.Kind, request.Color, request.ClearColor, user.UserId!.Value, request.IsPrivate), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<UpdateListResponse>(StatusCodes.Status200OK)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        string? Name,
        Guid? AreaId,
        bool ClearArea,
        Guid? LinkedPlanId,
        bool ClearLinkedPlan,
        string? Kind,
        string? Color,
        bool ClearColor,
        Guid RequestedByUserId,
        bool? IsPrivate = null) : ICommand<UpdateListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, UpdateListResponse>
    {
        private static readonly Regex HexColorRegex = new("^#[0-9A-Fa-f]{6}$", RegexOptions.Compiled);

        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IResponsibilityAreaReader areas,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _areas = areas;
        }

        public async Task<UpdateListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (command.Name is not null && string.IsNullOrWhiteSpace(command.Name))
                throw new ListException(ListErrorCode.InvalidInput, "List name cannot be empty.");

            if (command.Color is not null && !HexColorRegex.IsMatch(command.Color))
                throw new ListException(ListErrorCode.InvalidInput, "List color must be a hex value in the format #RRGGBB.");

            var listId = ListId.From(command.ListId);

            var list = await _dbContext.Set<SharedList>()
                .SingleOrDefaultAsync(l => l.Id == listId, cancellationToken);

            if (list is null)
                throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, list.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            await _household.RequireWriteAsync(list, command.RequestedByUserId, cancellationToken);

            list.RequireActive();
            if (command.IsPrivate is { } isPrivate)
            {
                var creator = await _household.FindMemberByAccountAsync(list.FamilyId.Value, command.RequestedByUserId, cancellationToken);
                if (creator is null || creator.Id != list.CreatedByMemberId || creator.Role == "Pet")
                    throw new ListException(ListErrorCode.AccessDenied, "Only the creator can change list privacy.");
                list.SetPrivacy(isPrivate, creator.Role == "Child");
            }

            if (command.AreaId is { } area && !await _areas.IsActiveAsync(list.FamilyId.Value, area, cancellationToken))
                throw new ListException(ListErrorCode.InvalidInput, "The Area is not an active one of this household.");

            ListName? newName = command.Name is not null
                ? ListName.Create(command.Name)
                : null;

            var newAreaId = command.AreaId.HasValue
                ? ResponsibilityDomainId.From(command.AreaId.Value)
                : (ResponsibilityDomainId?)null;

            ListKind? newKind = command.Kind is not null
                ? ListKind.Create(command.Kind)
                : null;

            // linkedPlanId maps to LinkedEntityType = "CalendarEvent"
            string? newLinkedEntityType = command.LinkedPlanId.HasValue ? "CalendarEvent" : null;
            Guid? newLinkedEntityId = command.LinkedPlanId;

            list.UpdateMetadata(
                newName,
                newAreaId,
                command.ClearArea,
                newLinkedEntityType,
                newLinkedEntityId,
                command.ClearLinkedPlan,
                newKind,
                DateTime.UtcNow);

            if (command.ClearColor)
                list.SetColor(null, DateTime.UtcNow);
            else if (command.Color is not null)
                list.SetColor(command.Color, DateTime.UtcNow);

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            var linkedPlanId = list.LinkedEntityType == "CalendarEvent" ? list.LinkedEntityId : (Guid?)null;

            return new UpdateListResponse(
                list.Id.Value,
                list.Name.Value,
                list.Color,
                list.AreaId?.Value,
                linkedPlanId,
                list.Kind.Value);
        }
    }
}
