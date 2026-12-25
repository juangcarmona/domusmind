using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Temporal;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family.GetHouseholdTimeline;

public sealed class GetHouseholdTimelineQueryHandler
    : IQueryHandler<GetHouseholdTimelineQuery, HouseholdTimelineResponse>
{
    private readonly IDomusMindDbContext _dbContext;
    private readonly IFamilyAuthorizationService _authorizationService;
    private readonly ICalendarPlanReader _plans;
    private readonly ITaskReader _taskReader;

    public GetHouseholdTimelineQueryHandler(
        IDomusMindDbContext dbContext,
        IFamilyAuthorizationService authorizationService,
        ITaskReader taskReader,
        ICalendarPlanReader plans)
    {
        _dbContext = dbContext;
        _authorizationService = authorizationService;
        _taskReader = taskReader;
        _plans = plans;
    }

    public async Task<HouseholdTimelineResponse> Handle(
        GetHouseholdTimelineQuery query,
        CancellationToken cancellationToken)
    {
        var canAccess = await _authorizationService.CanAccessFamilyAsync(
            query.RequestedByUserId, query.FamilyId, cancellationToken);

        if (!canAccess)
            throw new FamilyException(FamilyErrorCode.AccessDenied, "Access to this family is denied.");

        var familyId = FamilyId.From(query.FamilyId);

        var calendarEvents = await _plans.GetPlansAsync(query.FamilyId, cancellationToken);

        var tasks = await _taskReader.ListAsync(query.FamilyId, new TaskListFilter(), cancellationToken);
        var routines = await _taskReader.ListRoutinesAsync(query.FamilyId, false, null, cancellationToken);

        var calendarEntries = calendarEvents
            .Select(e =>
            {
                var (date, _, _, _) = e.Format();
                return new HouseholdTimelineEntry(
                    e.Id,
                    "CalendarEvent",
                    e.Title,
                    date,
                    e.Status);
            });

        var taskEntries = tasks
            .Select(t =>
            {
                var (dueDate, _) = TemporalParser.FormatTaskSchedule(t.DueDate, t.DueTime);
                return new HouseholdTimelineEntry(
                    t.Id,
                    "Task",
                    t.Title,
                    dueDate,
                    t.Status);
            });

        var routineEntries = routines
            .Select(r => new HouseholdTimelineEntry(
                r.Id,
                "Routine",
                r.Name,
                null,
                r.Status));

        var entries = calendarEntries
            .Concat(taskEntries)
            .Concat(routineEntries)
            .OrderBy(e => e.EffectiveDate is null ? 1 : 0)
            .ThenBy(e => e.EffectiveDate)
            .ToList();

        return new HouseholdTimelineResponse(entries);
    }
}
