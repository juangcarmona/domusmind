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

internal static class UpdateRoutine
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPut("/api/routines/{id:guid}", async (Guid id, UpdateRoutineRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new UpdateRoutineCommand(id, request.Name, request.Scope, request.Color, request.Frequency, request.DaysOfWeek, request.DaysOfMonth, request.MonthOfYear, request.Time, request.EndTime, request.TargetMemberIds, request.AreaId, currentUser.UserId.Value, request.LastDayOfMonth, request.EndDate, request.Reminder), ct);
                return Results.Ok(result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).Produces<UpdateRoutineResponse>(StatusCodes.Status200OK).RequireAuthorization().WithTags("Routines");
    }

    internal sealed record UpdateRoutineCommand(
        Guid RoutineId,
        string Name,
        string Scope,
        string Color,
        string Frequency,
        IReadOnlyCollection<DayOfWeek> DaysOfWeek,
        IReadOnlyCollection<int> DaysOfMonth,
        int? MonthOfYear,
        TimeOnly? Time,
        TimeOnly? EndTime,
        IReadOnlyCollection<Guid> TargetMemberIds,
        Guid? AreaId,
        Guid RequestedByUserId = default,
        bool LastDayOfMonth = false,
        DateOnly? EndDate = null,
        RoutineReminder? Reminder = null)
        : ICommand<UpdateRoutineResponse>;

    internal sealed class UpdateRoutineCommandHandler
        : ICommandHandler<UpdateRoutineCommand, UpdateRoutineResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;
        private readonly IHouseholdReader _household;

        public UpdateRoutineCommandHandler(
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

        public async Task<UpdateRoutineResponse> Handle(
            UpdateRoutineCommand command,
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
                command.RequestedByUserId,
                routine.FamilyId.Value,
                cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            await _areas.RequireActiveAsync(routine.FamilyId, command.AreaId, cancellationToken);

            await _household.RequireMembersAsync(routine.FamilyId, command.TargetMemberIds ?? [], cancellationToken);
            if (command.Reminder?.AtItsOwnTime == true &&
                (await _household.FindMemberByAccountAsync(routine.FamilyId.Value, command.RequestedByUserId, cancellationToken))?.Role != "Adult")
                throw new TasksException(TasksErrorCode.AccessDenied, "Only an adult can send a reminder in quiet hours. Choose another time.");

            var today = await _household.TodayAsync(routine.FamilyId, cancellationToken);

            try
            {
                var newName = RoutineName.Create(command.Name);
                var newScope = ParseScope(command.Scope);
                var newColor = HexColor.From(command.Color);
                var newSchedule = BuildSchedule(command).WithEndDate(command.EndDate).WithReminder(command.Reminder);
                var targetMembers = (command.TargetMemberIds ?? Array.Empty<Guid>())
                    .Distinct()
                    .Select(MemberId.From)
                    .ToArray();
                var newAreaId = command.AreaId.HasValue
                    ? ResponsibilityDomainId.From(command.AreaId.Value)
                    : (ResponsibilityDomainId?)null;

                routine.Update(
                    newName,
                    newScope,
                    newColor,
                    newSchedule,
                    newAreaId,
                    targetMembers,
                    today);
                await RoutineReminderTiming.ValidateExceptionAsync(routine, today, _household, cancellationToken);

                await _eventLogWriter.WriteAsync([routine], cancellationToken);
                routine.ClearDomainEvents();

                return new UpdateRoutineResponse(
                    routine.Id.Value,
                    routine.Name.Value,
                    routine.Scope.ToString(),
                    routine.Color.Value,
                    routine.Schedule.Frequency.ToString(),
                    routine.Schedule.DaysOfWeek.ToArray(),
                    routine.Schedule.DaysOfMonth.ToArray(),
                    routine.Schedule.MonthOfYear,
                    routine.Schedule.Time,
                    routine.Schedule.EndTime,
                    routine.TargetMemberIds.Select(x => x.Value).ToArray(),
                    routine.Status.ToString(),
                    routine.AreaId?.Value,
                    routine.Schedule.LastDayOfMonth,
                    routine.Schedule.EndDate,
                    routine.Schedule.Reminder);
            }
            catch (ArgumentException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }
            catch (InvalidOperationException ex)
            {
                throw new TasksException(TasksErrorCode.InvalidInput, ex.Message);
            }
        }

        private static RoutineScope ParseScope(string raw)
        {
            if (!Enum.TryParse<RoutineScope>(raw, true, out var value))
                throw new InvalidOperationException("Routine scope is invalid.");

            return value;
        }

        private static RoutineSchedule BuildSchedule(UpdateRoutineCommand command)
        {
            if (!Enum.TryParse<RoutineFrequency>(command.Frequency, true, out var frequency))
                throw new InvalidOperationException("Routine frequency is invalid.");

            return frequency switch
            {
                RoutineFrequency.Daily => RoutineSchedule.Daily(command.Time, command.EndTime),

                RoutineFrequency.Weekly => RoutineSchedule.Weekly(
                    command.DaysOfWeek ?? Array.Empty<DayOfWeek>(),
                    command.Time,
                    command.EndTime),

                RoutineFrequency.Monthly => RoutineSchedule.Monthly(
                    command.DaysOfMonth ?? Array.Empty<int>(),
                    command.Time,
                    command.EndTime,
                    command.LastDayOfMonth),

                RoutineFrequency.Yearly => RoutineSchedule.Yearly(
                    command.MonthOfYear ?? throw new InvalidOperationException("Yearly routine requires month of year."),
                    command.DaysOfMonth ?? Array.Empty<int>(),
                    command.Time,
                    command.EndTime,
                    command.LastDayOfMonth),

                _ => throw new InvalidOperationException("Unsupported routine frequency.")
            };
        }
    }
}
