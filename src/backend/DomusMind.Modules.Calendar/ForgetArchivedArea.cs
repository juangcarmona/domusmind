using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

/// <summary>Calendar owns the reaction of Plans to an archived Area (BR-AREAS-ARCHIVED-LEAVES-WORK).</summary>
internal sealed class ForgetArchivedArea(CalendarDbContext db, IEventLogWriter events) : IDomainEventHandler<ResponsibilityDomainArchived>
{
    public async Task Handle(ResponsibilityDomainArchived domainEvent, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(domainEvent.FamilyId);
        var area = ResponsibilityDomainId.From(domainEvent.ResponsibilityDomainId);
        var plans = await db.Set<CalendarEvent>()
            .Where(plan => plan.FamilyId == family && plan.AreaId == area).ToListAsync(cancellationToken);

        foreach (var plan in plans) plan.ForgetArea();
        await events.WriteAsync([.. plans], cancellationToken);
        foreach (var plan in plans) plan.ClearDomainEvents();
    }
}
