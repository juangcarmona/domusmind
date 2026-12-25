using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public sealed class TemporalListReader(IDomusMindDbContext db) : ITemporalListReader
{
    public async Task<IReadOnlyList<TemporalListItem>> ReadAsync(Guid familyId,
        CancellationToken cancellationToken) => await db.Set<SharedList>().AsNoTracking()
        .Where(l => l.FamilyId == FamilyId.From(familyId))
        .SelectMany(l => l.Items, (l, i) => new { l, i })
        .Where(x => x.i.DueDate.HasValue || x.i.Reminder.HasValue || x.i.Repeat != null)
        .Select(x => new TemporalListItem(
            x.l.Id.Value, x.l.Name.Value, x.l.Color, x.i.Id.Value, x.i.Name.Value, x.i.Note,
            x.i.Checked, x.i.Importance, x.i.DueDate, x.i.Reminder, x.i.Repeat,
            x.i.ItemAreaId, x.i.TargetMemberId))
        .ToListAsync(cancellationToken);
}
