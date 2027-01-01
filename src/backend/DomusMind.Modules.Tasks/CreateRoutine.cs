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

internal static class CreateRoutine
{
    internal static void MapEndpoint(IEndpointRouteBuilder routes)
    {
        routes.MapPost("/api/routines", async (CreateRoutineRequest request, ICurrentUser currentUser, ICommandDispatcher commands, CancellationToken ct) =>
        {
            if (!currentUser.IsAuthenticated || currentUser.UserId is null) return Results.Unauthorized();
            try
            {
                var result = await commands.Dispatch(new CreateRoutineCommand(request.Name, request.FamilyId, request.Scope, request.Color, request.Frequency, request.DaysOfWeek, request.DaysOfMonth, request.MonthOfYear, request.Time, request.EndTime, request.TargetMemberIds, request.AreaId, currentUser.UserId.Value, request.LastDayOfMonth, request.EndDate, request.Reminder), ct);
                return Results.Created($"/api/routines/{result.RoutineId}", result);
            }
            catch (TasksException ex)
            {
                return TasksEndpointErrors.Result(ex);
            }
        }).Produces<CreateRoutineResponse>(StatusCodes.Status201Created).RequireAuthorization().WithTags("Routines");
    }

    internal sealed record CreateRoutineCommand(
        string Name,
        Guid FamilyId,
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
        : ICommand<CreateRoutineResponse>;

    internal sealed class CreateRoutineCommandHandler
        : ICommandHandler<CreateRoutineCommand, CreateRoutineResponse>
    {
        private readonly TasksDbContext _dbContext;
        private readonly IEventLogWriter _eventLogWriter;
        private readonly IFamilyAuthorizationService _authorizationService;
        private readonly IResponsibilityAreaReader _areas;
        private readonly IHouseholdReader _household;

        public CreateRoutineCommandHandler(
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

        public async Task<CreateRoutineResponse> Handle(
            CreateRoutineCommand command,
            CancellationToken cancellationToken)
        {
            if (string.IsNullOrWhiteSpace(command.Name))
                throw new TasksException(TasksErrorCode.InvalidInput, "Routine name is required.");

            if (string.IsNullOrWhiteSpace(command.Scope))
                throw new TasksException(TasksErrorCode.InvalidInput, "Routine scope is required.");

            if (string.IsNullOrWhiteSpace(command.Color))
                throw new TasksException(TasksErrorCode.InvalidInput, "Routine color is required.");

            if (string.IsNullOrWhiteSpace(command.Frequency))
                throw new TasksException(TasksErrorCode.InvalidInput, "Routine frequency is required.");

            var canAccess = await _authorizationService.CanAccessFamilyAsync(
                command.RequestedByUserId,
                command.FamilyId,
                cancellationToken);

            if (!canAccess)
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            await _areas.RequireActiveAsync(FamilyId.From(command.FamilyId), command.AreaId, cancellationToken);

            await _household.RequireMembersAsync(FamilyId.From(command.FamilyId), command.TargetMemberIds ?? [], cancellationToken);
            if (command.Reminder?.AtItsOwnTime == true &&
                (await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken))?.Role != "Adult")
                throw new TasksException(TasksErrorCode.AccessDenied, "Only an adult can send a reminder in quiet hours. Choose another time.");

            var today = await _household.TodayAsync(FamilyId.From(command.FamilyId), cancellationToken);

            var id = RoutineId.New();
            var familyId = FamilyId.From(command.FamilyId);
            var actor = await _household.FindMemberByAccountAsync(command.FamilyId, command.RequestedByUserId, cancellationToken);
            if (actor is null || actor.Role == "Pet")
                throw new TasksException(TasksErrorCode.AccessDenied, "Access to this family is denied.");

            var now = DateTime.UtcNow;

            try
            {
                var name = RoutineName.Create(command.Name);
                var scope = ParseScope(command.Scope);
                var color = HexColor.From(command.Color);
                var schedule = BuildSchedule(command).WithEndDate(command.EndDate).WithReminder(command.Reminder);
                var targetMembers = (command.TargetMemberIds ?? Array.Empty<Guid>())
                    .Distinct()
                    .Select(MemberId.From)
                    .ToArray();
                var areaId = command.AreaId.HasValue
                    ? ResponsibilityDomainId.From(command.AreaId.Value)
                    : (ResponsibilityDomainId?)null;

                var routine = Routine.Create(
                    id,
                    familyId,
                    name,
                    scope,
                    color,
                    schedule,
                    areaId,
                    targetMembers,
                    now,
                    today, actor.Id);
                routine.ValidateQuietHoursException(today);

                _dbContext.Set<Routine>().Add(routine);

                await _eventLogWriter.WriteAsync([routine], cancellationToken);
                routine.ClearDomainEvents();

                return new CreateRoutineResponse(
                    routine.Id.Value,
                    routine.FamilyId.Value,
                    routine.Name.Value,
                    routine.Scope.ToString(),
                    routine.Color.Value,
                    schedule.Frequency.ToString(),
                    schedule.DaysOfWeek.ToArray(),
                    schedule.DaysOfMonth.ToArray(),
                    schedule.MonthOfYear,
                    schedule.Time,
                    schedule.EndTime,
                    routine.TargetMemberIds.Select(x => x.Value).ToArray(),
                    routine.Status.ToString(),
                    routine.AreaId?.Value,
                    routine.CreatedAtUtc,
                    schedule.LastDayOfMonth,
                    routine.Schedule.EndDate,
                    routine.Schedule.Reminder);
            }
            catch (Exception ex) when (ex is InvalidOperationException or ArgumentException)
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

        private static RoutineSchedule BuildSchedule(CreateRoutineCommand command)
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
