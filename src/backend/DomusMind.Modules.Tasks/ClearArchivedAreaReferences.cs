using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Tasks;
using DomusMind.Modules.Tasks.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Tasks;

/// <summary>Tasks owns the reaction to an archived Area (BR-TASKS-ARCHIVED-AREA-CLEARED).</summary>
internal sealed class ClearArchivedAreaReferences(TasksDbContext db, IEventLogWriter events)
    : IDomainEventHandler<ResponsibilityDomainArchived>
{
    public async Task Handle(ResponsibilityDomainArchived domainEvent, CancellationToken cancellationToken)
    {
        var familyId = FamilyId.From(domainEvent.FamilyId);
        var areaId = ResponsibilityDomainId.From(domainEvent.ResponsibilityDomainId);
        var tasks = await db.Set<HouseholdTask>()
            .Where(x => x.FamilyId == familyId && x.AreaId == areaId)
            .ToListAsync(cancellationToken);
        var routines = await db.Set<Routine>()
            .Where(x => x.FamilyId == familyId && x.AreaId == areaId)
            .ToListAsync(cancellationToken);

        foreach (var task in tasks) task.ClearArea();
        foreach (var routine in routines) routine.ClearArea();
        await events.WriteAsync([.. tasks, .. routines], cancellationToken);
        foreach (var task in tasks) task.ClearDomainEvents();
        foreach (var routine in routines) routine.ClearDomainEvents();
    }
}
