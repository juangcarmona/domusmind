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

internal static class ReassignTask
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/tasks/{id:guid}/reassign", async (Guid id, ReassignTaskRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new ReassignTaskCommand(id, request.NewAssigneeId, currentUser.UserId.Value), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Tasks");
    }

    internal sealed record ReassignTaskCommand(
        Guid TaskId,
        Guid NewAssigneeId,
        Guid RequestedByUserId) : ICommand<ReassignTaskResponse>;

    internal sealed class ReassignTaskCommandHandler
        : ICommandHandler<ReassignTaskCommand, ReassignTaskResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IHouseholdReader _household;

        public ReassignTaskCommandHandler(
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

        public async Task<ReassignTaskResponse> Handle(
            ReassignTaskCommand command,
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

            await _household.RequireMembersAsync(task.FamilyId, [command.NewAssigneeId], cancellationToken);

            var previousAssigneeId = task.AssigneeId?.Value;
            var newAssigneeId = MemberId.From(command.NewAssigneeId);

            try
            {
                task.Reassign(newAssigneeId);
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            await _eventLogWriter.WriteAsync([task], cancellationToken);
            task.ClearDomainEvents();

            return new ReassignTaskResponse(command.TaskId, previousAssigneeId, command.NewAssigneeId);
        }
    }
}
