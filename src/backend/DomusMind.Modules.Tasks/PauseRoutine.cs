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
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal static class PauseRoutine
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/routines/{id:guid}/pause", async (Guid id, PauseRoutineRequest? request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new PauseRoutineCommand(id, currentUser.UserId.Value, request?.Until), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).Produces<PauseRoutineResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("Routines");
    }

    internal sealed record PauseRoutineCommand(
        Guid RoutineId,
        Guid RequestedByUserId,
        DateOnly? Until = null)
        : ICommand<PauseRoutineResponse>;

    internal sealed class PauseRoutineCommandHandler
        : ICommandHandler<PauseRoutineCommand, PauseRoutineResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public PauseRoutineCommandHandler(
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

        public async Task<PauseRoutineResponse> Handle(
            PauseRoutineCommand command,
            CancellationToken cancellationToken)
        {
            var routine = await _dbContext
                .Set<Routine>()
                .SingleOrDefaultAsync(
                    r => r.Id == RoutineId.From(command.RoutineId),
                    cancellationToken);

            if (routine is null)
                throw new TasksException(TasksErrorCode.RoutineNotFound, "Routine was not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, routine.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var today = await _household.TodayAsync(routine.FamilyId, cancellationToken);

            if (command.Until <= today)
                throw new TasksException(TasksErrorCode.InvalidInput, "A pause lasts until a later day.");

            try
            {
                routine.Pause(today, command.Until);
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.RoutineAlreadyPaused, ex.Message);
            }

            await _eventLogWriter.WriteAsync([routine], cancellationToken);
            routine.ClearDomainEvents();

            return new PauseRoutineResponse(command.RoutineId, routine.Status.ToString());
        }
    }
}
