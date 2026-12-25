using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Calendar-owned plan lookup for the assistant, read without tracking.</summary>
public sealed class ChatPlanTargets(DomusMindDbContext db) : IChatPlanTargets
{
    public Task<bool> IsActivePlanAsync(Guid familyId, Guid planId, CancellationToken cancellationToken) =>
        db.Set<CalendarEvent>().AsNoTracking().AnyAsync(x => x.Id.Value == planId
            && x.FamilyId == FamilyId.From(familyId) && x.Status != EventStatus.Cancelled, cancellationToken);
}
