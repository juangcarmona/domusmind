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
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.AspNetCore.Routing;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

internal static class CreateTask
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/tasks", async (CreateTaskRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new CreateTaskCommand(request.Title, request.FamilyId, request.Description, request.DueDate, request.DueTime, request.Color, request.AreaId, currentUser.UserId.Value, request.AssigneeId), ct);
                return Results.Created($"/api/tasks/{result.TaskId}", result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).RequireAuthorization().WithTags("Tasks");
    }

    internal sealed record CreateTaskCommand(
        string Title,
        Guid FamilyId,
        string? Description,
        string? DueDate,
        string? DueTime,
        string? Color,
        Guid? AreaId,
        Guid RequestedByUserId = default,
        Guid? AssigneeId = null)
        : ICommand<CreateTaskResponse>;

    internal sealed class CreateTaskCommandHandler
        : ICommandHandler<CreateTaskCommand, CreateTaskResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;
        private readonly IHouseholdReader _household;

        public CreateTaskCommandHandler(
            TasksDbContext dbContext,
            IEventLogWriter eventLogWriter,
            IFamilyAuthorizationService authorizationService,
            IResponsibilityAreaReader areas,
            IHouseholdReader household)
        {
            _dbContext = dbContext;
            _eventLogWriter = eventLogWriter;
            _authorizationService = authorizationService;
            _areas = areas;
            _household = household;
        }

        public async Task<CreateTaskResponse> Handle(
            CreateTaskCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Title))
                throw new TasksException(TasksErrorCode.InvalidInput, "Task title is required.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId, command.FamilyId, cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            await _areas.RequireActiveAsync(FamilyId.From(command.FamilyId), command.AreaId, cancellationToken);

            if (command.AssigneeId is { } person)
                await _household.RequireAssigneeAsync(FamilyId.From(command.FamilyId), person, cancellationToken);

            TaskSchedule schedule;
            try
            {
                schedule = TaskTemporal.ParseTaskSchedule(command.DueDate, command.DueTime);
            }
            catch (Exception ex) when (ex is FormatException or ArgumentException)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            TaskTitle title;
            HexColor taskColor;
            try
            {
                title = TaskTitle.Create(command.Title);
                taskColor = HexColor.From(command.Color ?? "#3B82F6");
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }

            var id = TaskId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var actor = await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;
            var areaId = command.AreaId.HasValue
                ? ResponsibilityDomainId.From(command.AreaId.Value)
                : (ResponsibilityDomainId?)null;

            var task = HouseholdTask.Create(id, familyId, title, command.Description, schedule, taskColor, areaId, now, actor.Id);
            if (command.AssigneeId is { } assignee) task.Assign(MemberId.From(assignee));
            _dbContext.Set<HouseholdTask>().Add(task);

            await _eventLogWriter.WriteAsync([task], cancellationToken);
            task.ClearDomainEvents();

            var (dueDate, dueTime) = TaskTemporal.FormatTaskSchedule(schedule);

            return new CreateTaskResponse(
                id.Value, familyId.Value, title.Value,
                command.Description, dueDate, dueTime,
                task.Status.ToString(), taskColor.Value, areaId?.Value, now);
        }
    }
}
