using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Lists;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramResourceOptions(IDomusMindDbContext db, IResponsibilityAreaReader areaReader)
{
    public async Task<(IReadOnlyList<TelegramResourceOption> Options, bool Truncated)> ReadAsync(Guid familyId, CancellationToken ct)
    {
        var family = FamilyId.From(familyId); const int limit = 200;
        var plans = await db.Set<CalendarEvent>().AsNoTracking().Where(x => x.FamilyId == family && x.Status == EventStatus.Scheduled)
            .OrderBy(x => x.Time.Date).ThenBy(x => x.Id).Take(limit + 1).Select(x => new { Id = x.Id.Value, Name = x.Title.Value }).ToListAsync(ct);
        var tasks = await db.Set<HouseholdTask>().AsNoTracking().Where(x => x.FamilyId == family && x.Status == HouseholdTaskStatus.Pending)
            .OrderBy(x => x.Id).Take(limit + 1).Select(x => new { Id = x.Id.Value, Name = x.Title.Value }).ToListAsync(ct);
        var lists = await db.Set<SharedList>().ForHouseholdGroup(family).Where(x => !x.IsArchived)
            .OrderBy(x => x.Id).Take(limit + 1).Select(x => new { Id = x.Id.Value, Name = x.Name.Value }).ToListAsync(ct);
        var areas = await areaReader.GetActiveAsync(familyId, null, limit + 1, ct);
        return (plans.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda"]))
            .Concat(tasks.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda", "Tasks"])))
            .Concat(lists.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda", "Lists"])))
            .Concat(areas.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Areas"]))).ToArray(),
            plans.Count > limit || tasks.Count > limit || lists.Count > limit || areas.Count > limit);
    }
}
