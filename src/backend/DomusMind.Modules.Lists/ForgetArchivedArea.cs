using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Modules.Lists.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

/// <summary>Lists owns the reaction to an archived Area (BR-AREAS-ARCHIVED-LEAVES-WORK).</summary>
internal sealed class ForgetArchivedArea(ListsDbContext db, IEventLogWriter events) : IDomainEventHandler<ResponsibilityDomainArchived>
{
    public async Task Handle(ResponsibilityDomainArchived domainEvent, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(domainEvent.FamilyId);
        var area = ResponsibilityDomainId.From(domainEvent.ResponsibilityDomainId);
        var lists = await db.Set<SharedList>().Include(list => list.Items)
            .Where(list => list.FamilyId == family && (list.AreaId == area || list.Items.Any(item => item.ItemAreaId == area.Value)))
            .ToListAsync(cancellationToken);

        foreach (var list in lists) list.ForgetArea(area, DateTime.UtcNow);
        await events.WriteAsync([.. lists], cancellationToken);
        foreach (var list in lists) list.ClearDomainEvents();
    }
}
