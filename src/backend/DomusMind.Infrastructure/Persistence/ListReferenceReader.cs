using DomusMind.Domain.Calendar;
using DomusMind.Modules.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

public sealed class ListReferenceReader(DomusMindDbContext db) : IListReferenceReader
{
    public async Task<ListCalendarEventReference?> FindCalendarEventAsync(Guid eventId,
        CancellationToken cancellationToken)
    {
        var id = CalendarEventId.From(eventId);
        var found = await db.Set<CalendarEvent>().AsNoTracking().Where(e => e.Id == id)
            .Select(e => new { FamilyId = e.FamilyId, Title = e.Title.Value }).SingleOrDefaultAsync(cancellationToken);
        return found is null ? null : new ListCalendarEventReference(found.FamilyId.Value, found.Title);
    }
}
