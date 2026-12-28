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

internal static class UnassignTask
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/tasks/{id:guid}/unassign", async (Guid id, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new UnassignTaskCommand(id, currentUser.UserId.Value), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Tasks");
    }

    internal sealed record UnassignTaskCommand(
        Guid TaskId,
        Guid RequestedByUserId) : ICommand<UnassignTaskResponse>;

    internal sealed class UnassignTaskCommandHandler
        : ICommandHandler<UnassignTaskCommand, UnassignTaskResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;

        public UnassignTaskCommandHandler(
            TasksDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
        }

        public async Task<UnassignTaskResponse> Handle(
            UnassignTaskCommand command,
            CancellationToken cancellationToken)
        {
            var task = await _dbContext.Set<HouseholdTask>()
                .SingleOrDefaultAsync(t => t.Id == TaskId.From(command.TaskId), cancellationToken);

            if (task is null)
                throw new TasksException(TasksErrorCode.TaskNotFound, "Task not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, task.FamilyId.Value, cancellationToken);
            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var previousAssigneeId = task.AssigneeId?.Value;
            try
            {
                task.Unassign();
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([task], cancellationToken);
            task.ClearDomainEvents();

            return new UnassignTaskResponse(command.TaskId, previousAssigneeId!.Value);
        }
    }
}
