using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Abstractions.Validation;
using DomusMind.Contracts.Errors;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal static class RenameList
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes) =>
        routes.MapPatch("/api/shared-lists/{listId:guid}/name", async (Guid listId, RenameListRequest request, ICurrentUser user, ICommandDispatcher commands, IListChangePublisher changes, CancellationToken ct) =>
        {
            try
            {
                var response = await commands.Dispatch(new Command(listId, request.Name, user.UserId!.Value), ct);
                changes.Publish(listId);
                return Results.Ok(response);
            }
            catch (ListException ex) { return ListEndpoints.Error(ex); }
        })
        .RequireAuthorization()
        .WithTags(ListEndpoints.Tag)
        .Produces<RenameListResponse>(StatusCodes.Status200OK)
        .Produces<RequestValidationFailedResponse>(StatusCodes.Status400BadRequest)
        .Produces(StatusCodes.Status404NotFound)
        .Produces(StatusCodes.Status403Forbidden)
        .Produces(StatusCodes.Status409Conflict);

    internal sealed record Command(
        Guid ListId,
        string NewName,
        Guid RequestedByUserId) : ICommand<RenameListResponse>;

    internal sealed class Handler
        : ICommandHandler<Command, RenameListResponse>
    {
        private readonly ListsDbContext _dbContext;
        private readonly IHouseholdReader _household;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public Handler(
            ListsDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _household = household;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<RenameListResponse> Handle(
            Command command,
            CancellationToken cancellationToken)
        {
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

            ListName newName;
            try
            {
                newName = ListName.Create(command.NewName);
            }
            catch (ArgumentException ex)
            {
                throw new ListException(ListErrorCode.InvalidInput, ex.Message);
            }

            list.Rename(newName, DateTime.UtcNow);

            await _eventLogWriter.WriteAsync([list], cancellationToken);
            list.ClearDomainEvents();
            await _dbContext.SaveChangesAsync(cancellationToken);

            return new RenameListResponse(list.Id.Value, list.Name.Value);
        }
    }

    internal sealed class Validator : IValidator<Command>
    {
        public const string NameRequired = "list_name_required";

        public Task<ValidationResult> Validate(Command instance, CancellationToken cancellationToken)
            => Task.FromResult(string.IsNullOrWhiteSpace(instance.NewName)
                ? ValidationResult.Failure(NameRequired)
                : ValidationResult.Success());
    }
}
