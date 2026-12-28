using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using DomusMind.Modules.Tasks.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Telegram;

public sealed class TelegramResourceOptions(ISharedListCatalogReader listsReader, IResponsibilityAreaReader areaReader, ITaskReader taskReader,
    ICalendarPlanReader planReader)
{
    public async Task<(IReadOnlyList<TelegramResourceOption> Options, bool Truncated)> ReadAsync(Guid familyId, CancellationToken ct)
    {
        var family = FamilyId.From(familyId); const int limit = 200;
        var plans = await planReader.GetScheduledOptionsAsync(familyId, limit + 1, ct);
        var tasks = (await taskReader.ListAsync(familyId, new TaskListFilter(PendingOnly: true, Limit: limit + 1), ct))
            .Select(x => new { x.Id, Name = x.Title }).ToList();
        var lists = await listsReader.ReadVisibleActiveAsync(familyId, limit + 1, ct);
        var areas = await areaReader.GetActiveAsync(familyId, null, limit + 1, ct);
        return (plans.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda"]))
            .Concat(tasks.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda", "Tasks"])))
            .Concat(lists.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Agenda", "Lists"])))
            .Concat(areas.Take(limit).Select(x => new TelegramResourceOption(x.Id, x.Name, ["Areas"]))).ToArray(),
            plans.Count > limit || tasks.Count > limit || lists.Count > limit || areas.Count > limit);
    }
}
