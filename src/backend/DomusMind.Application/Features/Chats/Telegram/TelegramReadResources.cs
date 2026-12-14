using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramReadResources(IDomusMindDbContext db)
{
    public async Task<bool> IsValidAsync(Guid familyId, TelegramReadScope scope, CancellationToken ct)
    {
        if (scope.AllSharedResources) return true;
        var family = FamilyId.From(familyId); var allowed = new HashSet<Guid>();
        if (scope.Allows("Agenda"))
        {
            var ids = scope.ResourceIds.Select(CalendarEventId.From).ToArray();
            allowed.UnionWith((await db.Set<CalendarEvent>().AsNoTracking()
                .Where(x => x.FamilyId == family && ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct)).Select(x => x.Value));
        }
        if (scope.Allows("Tasks") || scope.Allows("Agenda"))
        {
            var ids = scope.ResourceIds.Select(TaskId.From).ToArray();
            allowed.UnionWith((await db.Set<HouseholdTask>().AsNoTracking()
                .Where(x => x.FamilyId == family && ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct)).Select(x => x.Value));
        }
        if (scope.Allows("Lists") || scope.Allows("Agenda"))
        {
            var ids = scope.ResourceIds.Select(ListId.From).ToArray();
            allowed.UnionWith((await db.Set<SharedList>().ForHouseholdGroup(family).Where(x => ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct)).Select(x => x.Value));
        }
        if (scope.Allows("Areas"))
        {
            var ids = scope.ResourceIds.Select(ResponsibilityDomainId.From).ToArray();
            allowed.UnionWith((await db.Set<ResponsibilityDomain>().AsNoTracking()
                .Where(x => x.FamilyId == family && ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct)).Select(x => x.Value));
        }
        return scope.ResourceIds.All(allowed.Contains);
    }
}
