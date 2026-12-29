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
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal static class RescheduleTask
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/tasks/{id:guid}/reschedule", async (Guid id, RescheduleTaskRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new RescheduleTaskCommand(id, request.DueDate, request.DueTime, request.Title, request.Color, currentUser.UserId.Value, request.Details), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Tasks");
    }

    internal sealed record RescheduleTaskCommand(
        Guid TaskId,
        string? DueDate,
        string? DueTime,
        string? Title,
        string? Color,
        Guid RequestedByUserId,
        TaskDetails? Details = null)
        : ICommand<RescheduleTaskResponse>;

    internal sealed class RescheduleTaskCommandHandler
        : ICommandHandler<RescheduleTaskCommand, RescheduleTaskResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;

        public RescheduleTaskCommandHandler(
            TasksDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IResponsibilityAreaReader areas)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _areas = areas;
        }

        public async Task<RescheduleTaskResponse> Handle(
            RescheduleTaskCommand command,
            CancellationToken cancellationToken)
        {
            var task = await _dbContext
                .Set<HouseholdTask>()
                .SingleOrDefaultAsync(
                    t => t.Id == TaskId.From(command.TaskId),
                    cancellationToken);

            if (task is null)
                throw new TasksException(TasksErrorCode.TaskNotFound, "Task was not found.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, task.FamilyId.Value, cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            await _areas.RequireActiveAsync(task.FamilyId, command.Details?.AreaId, cancellationToken);

            TaskSchedule newSchedule;
            HexColor? newColor;
            try
            {
                newSchedule = TaskTemporal.ParseTaskSchedule(command.DueDate, command.DueTime);
                newColor = command.Color is null ? null : HexColor.From(command.Color);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException or InvalidOperationException)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            try
            {
                if (!string.IsNullOrWhiteSpace(command.Title))
                {
                    task.Rename(TaskTitle.Create(command.Title));
                }
                task.Reschedule(newSchedule);
                if (newColor is not null)
                {
                    task.Repaint(newColor);
                }
                if (command.Details is { } details)
                {
                    task.Describe(string.IsNullOrWhiteSpace(details.Description) ? null : details.Description.Trim(),
                        details.AreaId is { } area ? ResponsibilityDomainId.From(area) : null);
                }
            }
            catch (InvalidOperationException ex) when (ex.Message.Contains("completed"))
            {
                throw new TasksException(TasksErrorCode.TaskAlreadyCompleted, ex.Message);
            }
            catch (ArgumentException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.TaskAlreadyCancelled, ex.Message);
            }

            await _eventLogWriter.WriteAsync([task], cancellationToken);
            task.ClearDomainEvents();

            var (dueDate, dueTime) = TaskTemporal.FormatTaskSchedule(newSchedule);

            return new RescheduleTaskResponse(command.TaskId, dueDate, dueTime, task.Status.ToString(), task.Color.Value);
        }
    }
}
