using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;

namespace DomusMind.Modules.Lists;

internal static class CreateList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPost("/api/shared-lists", async (CreateListRequest request, ICurrentUser user, ICommandDispatcher commands, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(request.FamilyId, request.Name, request.Kind, request.AreaId, request.LinkedPlanId, user.UserId!.Value, request.IsPrivate), ct);
                return Results.Created($"/api/shared-lists/{response.ListId}", response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<CreateListResponse>(StatusCodes.Status201Created)
        .Produces(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status401Unauthorized)
        .Produces(StatusCodes.Status403Forbidden);

    internal sealed record Command(
        Guid FamilyId,
        string Name,
        string? Kind,
        Guid? AreaId,
        Guid? LinkedEntityId,
        Guid RequestedByUserId,
        bool IsPrivate = false) : ICommand<CreateListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, CreateListResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;
        private readonly IResponsibilityAreaReader _areas;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household,
            IResponsibilityAreaReader areas)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
            _areas = areas;
        }

        public async Task<CreateListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new ListException(ListErrorCode.InvalidInput, "List name is required.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            if (command.AreaId is { } area && !await _areas.IsActiveAsync(command.FamilyId, area, cancellationToken))
                throw new ListException(ListErrorCode.InvalidInput, "The Area is not an active one of this household.");

            ListName name;
            ListKind kind;
            try
            {
                name = ListName.Create(command.Name);
                kind = ListKind.Create(command.Kind ?? "general");
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            var id = ListId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var areaId = command.AreaId.HasValue
                ? ResponsibilityDomainId.From(command.AreaId.Value)
                : (ResponsibilityDomainId?)null;
            var actor = await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new ListException(ListErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;

            var list = SharedList.Create(
                id, familyId, name, kind, areaId,
                command.LinkedEntityId.HasValue ? "CalendarEvent" : null,
                command.LinkedEntityId, now, actor.Id);

            if (command.IsPrivate)
                list.SetPrivacy(true, actor.Role == "Child");

            _dbContext.Set<SharedList>().Add(list);
            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            var linkedPlanId = command.LinkedEntityId;

            return new CreateListResponse(
                id.Value,
                familyId.Value,
                name.Value,
                kind.Value,
                areaId?.Value,
                linkedPlanId,
                now, list.CreatedByMemberId, command.IsPrivate);
        }
    }
}
