using DomusMind.Modules.Lists.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Lists;

internal sealed class TemporalListReader(ListsDbContext db) : ITemporalListReader, ISharedTemporalListReader
{
    public Task<IReadOnlyList<TemporalListItem>> ReadSharedAsync(Guid familyId, CancellationToken cancellationToken) =>
        ReadAsync(familyId, cancellationToken);

    public async Task<IReadOnlyList<TemporalListItem>> ReadAsync(Guid familyId, CancellationToken cancellationToken,
        Guid? privateOwner = null, bool childListsOnly = false) => await db.Set<SharedList>().AsNoTracking()
        .Where(l => l.FamilyId == FamilyId.From(familyId) && !l.IsArchived &&
            (l.Visibility == ListVisibility.Shared ||
             l.Visibility == ListVisibility.Private && privateOwner.HasValue && l.CreatedByMemberId == privateOwner &&
             (!childListsOnly || l.PrivateAsChild)))
        .SelectMany(l => l.Items, (l, i) => new { l, i })
        .Where(x => x.i.DueDate.HasValue || x.i.Reminder.HasValue || x.i.Repeat != null)
        .Select(x => new TemporalListItem(
            x.l.Id.Value, x.l.Name.Value, x.l.Color, x.i.Id.Value, x.i.Name.Value, x.i.Note,
            x.i.Checked, x.i.Importance, x.i.DueDate, x.i.Reminder, x.i.Repeat,
            x.i.ItemAreaId, x.i.TargetMemberId, x.i.RepeatSetOn, x.l.Visibility == ListVisibility.Private))
        .ToListAsync(cancellationToken);
}
