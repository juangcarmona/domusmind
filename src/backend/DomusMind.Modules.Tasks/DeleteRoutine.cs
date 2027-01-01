using DomusMind.Modules.Family.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Contracts.Tasks;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal static class DeleteRoutine
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapDelete("/api/routines/{id:guid}", async (Guid id, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new DeleteRoutineCommand(id, currentUser.UserId.Value), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).Produces<DeleteRoutineResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("Routines");
    }

    internal sealed record DeleteRoutineCommand(Guid RoutineId, Guid RequestedByUserId)
        : ICommand<DeleteRoutineResponse>;

    internal sealed class DeleteRoutineCommandHandler
        : ICommandHandler<DeleteRoutineCommand, DeleteRoutineResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public DeleteRoutineCommandHandler(
            TasksDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _household = household;
        }

        public async Task<DeleteRoutineResponse> Handle(
            DeleteRoutineCommand command,
            CancellationToken cancellationToken)
        {
            var routine = await _dbContext.Set<Routine>()
                .SingleOrDefaultAsync(r => r.Id == RoutineId.From(command.RoutineId), cancellationToken);

            if (routine is null)
                throw new TasksException(TasksErrorCode.RoutineNotFound, "Routine was not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, routine.FamilyId.Value, cancellationToken);
            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var actor = await _household.FindMemberByAccountAsync(routine.FamilyId.Value, command.RequestedByUserId, cancellationToken);
            if (actor?.CanRemove(routine.CreatedByMemberId) != true)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            routine.Delete();
            _dbContext.Set<Routine>().Remove(routine);
            await _eventLogWriter.WriteAsync([routine], cancellationToken);
            routine.ClearDomainEvents();

            return new DeleteRoutineResponse(command.RoutineId);
        }
    }
}
