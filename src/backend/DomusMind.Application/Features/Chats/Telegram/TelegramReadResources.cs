using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Domain.Tasks;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramReadResources(IDomusMindDbContext db, ISharedListCatalogReader listsReader, IResponsibilityAreaReader areas,
    ICalendarPlanReader plans)
{
    public async Task<bool> IsValidAsync(Guid familyId, TelegramReadScope scope, CancellationToken ct)
    {
        if (scope.AllSharedResources) return true;
        var family = FamilyId.From(familyId); var allowed = new HashSet<Guid>();
        if (scope.Allows("Agenda"))
        {
            allowed.UnionWith(await plans.GetExistingIdsAsync(familyId, scope.ResourceIds, ct));
        }
        if (scope.Allows("Tasks") || scope.Allows("Agenda"))
        {
            var ids = scope.ResourceIds.Select(TaskId.From).ToArray();
            allowed.UnionWith((await db.Set<HouseholdTask>().AsNoTracking()
                .Where(x => x.FamilyId == family && ids.Contains(x.Id)).Select(x => x.Id).ToListAsync(ct)).Select(x => x.Value));
        }
        if (scope.Allows("Lists") || scope.Allows("Agenda"))
        {
            allowed.UnionWith(await listsReader.FilterVisibleIdsAsync(familyId, scope.ResourceIds, ct));
        }
        if (scope.Allows("Areas"))
        {
            allowed.UnionWith(await areas.GetExistingIdsAsync(familyId, scope.ResourceIds, ct));
        }
        return scope.ResourceIds.All(allowed.Contains);
    }
}
