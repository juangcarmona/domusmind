using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Calendar.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Calendar;

/// <summary>Plan and Timeline Note reads for other modules, projected to Contracts records.</summary>
internal sealed class CalendarPlanReader(CalendarDbContext db) : ICalendarPlanReader
{
    public async Task<IReadOnlyList<CalendarPlanRecord>> GetPlansAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var plans = await db.Set<CalendarEvent>().AsNoTracking().Where(e => e.FamilyId == family)
            .OrderBy(e => e.Time.Date).ThenBy(e => e.Time.Time).ToListAsync(cancellationToken);
        return plans.Select(p => p.ToRecord()).ToArray();
    }

    public async Task<IReadOnlyList<CalendarPlanRecord>> GetActivePlansOverlappingAsync(Guid familyId, DateOnly start,
        DateOnly endExclusive, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var plans = await db.Set<CalendarEvent>().AsNoTracking()
            .Where(e => e.FamilyId == family
                     && e.Time.Date < endExclusive
                     && (e.Time.EndDate == null ? e.Time.Date >= start : e.Time.EndDate >= start)
                     && e.Status != EventStatus.Cancelled)
            .ToListAsync(cancellationToken);
        return plans.Select(p => p.ToRecord()).ToArray();
    }

    public async Task<CalendarPlanRecord?> FindAsync(Guid familyId, Guid planId, CancellationToken cancellationToken)
    {
        var id = CalendarEventId.From(planId);
        var family = FamilyId.From(familyId);
        var plan = await db.Set<CalendarEvent>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == id && x.FamilyId == family, cancellationToken);
        return plan?.ToRecord();
    }

    public async Task<CalendarPlanRecord?> FindAnyAsync(Guid planId, CancellationToken cancellationToken)
    {
        var id = CalendarEventId.From(planId);
        var plan = await db.Set<CalendarEvent>().AsNoTracking().SingleOrDefaultAsync(e => e.Id == id, cancellationToken);
        return plan?.ToRecord();
    }

    public Task<bool> IsActiveAsync(Guid familyId, Guid planId, CancellationToken cancellationToken)
    {
        var id = CalendarEventId.From(planId);
        var family = FamilyId.From(familyId);
        return db.Set<CalendarEvent>().AsNoTracking()
            .AnyAsync(x => x.Id == id && x.FamilyId == family && x.Status != EventStatus.Cancelled, cancellationToken);
    }

    public async Task<IReadOnlyList<CalendarPlanRecord>> GetScheduledAsync(Guid familyId,
        IReadOnlyCollection<Guid>? onlyIds, DateOnly from, DateOnly to, int take, CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var ids = onlyIds?.Select(CalendarEventId.From).ToArray();
        var plans = await db.Set<CalendarEvent>().AsNoTracking().Where(x => x.FamilyId == family
                && x.Status == EventStatus.Scheduled && (ids == null || ids.Contains(x.Id))
                && x.Time.Date <= to && (x.Time.EndDate ?? x.Time.Date) >= from)
            .OrderBy(x => x.Time.Date).ThenBy(x => x.Time.Time).ThenBy(x => x.Id).Take(take)
            .ToListAsync(cancellationToken);
        return plans.Select(p => p.ToRecord()).ToArray();
    }

    public async Task<IReadOnlyList<CalendarPlanOption>> GetScheduledOptionsAsync(Guid familyId, int take,
        CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var plans = await db.Set<CalendarEvent>().AsNoTracking()
            .Where(x => x.FamilyId == family && x.Status == EventStatus.Scheduled)
            .OrderBy(x => x.Time.Date).ThenBy(x => x.Id).Take(take)
            .Select(x => new { Id = x.Id.Value, Name = x.Title.Value }).ToListAsync(cancellationToken);
        return plans.Select(x => new CalendarPlanOption(x.Id, x.Name)).ToArray();
    }

    public async Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId, IReadOnlyCollection<Guid> ids,
        CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var keys = ids.Select(CalendarEventId.From).ToArray();
        var found = await db.Set<CalendarEvent>().AsNoTracking()
            .Where(x => x.FamilyId == family && keys.Contains(x.Id)).Select(x => x.Id).ToListAsync(cancellationToken);
        return found.Select(x => x.Value).ToArray();
    }

    public async Task<IReadOnlyList<CalendarPlanRecord>> GetContainingPlansAsync(Guid familyId, Guid memberId, DateOnly date, TimeOnly time,
        CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var member = MemberId.From(memberId);
        // A point falls inside a known interval. All-day and point events have no known duration.
        var candidates = await db.Set<CalendarEvent>().AsNoTracking().Where(item => item.FamilyId == family
            && item.Status == EventStatus.Scheduled
            && item.Time.Time != null && item.Time.EndTime != null && item.Time.EndDate != null
            && (item.Time.Date < date || item.Time.Date == date && item.Time.Time <= time)
            && (item.Time.EndDate > date || item.Time.EndDate == date && item.Time.EndTime > time))
            .OrderBy(item => item.Time.Date).ThenBy(item => item.Time.Time).ThenBy(item => item.Id)
            .ToListAsync(cancellationToken);
        return candidates.Where(item => item.ParticipantIds.Count == 0 || item.ParticipantIds.Contains(member)).Select(item => item.ToRecord()).ToArray();
    }

    public async Task<IReadOnlyList<CalendarTimelineNoteRecord>> GetNotesAsync(Guid familyId, DateOnly day, int take,
        CancellationToken cancellationToken)
    {
        var family = FamilyId.From(familyId);
        var notes = await db.Set<TimelineNote>().AsNoTracking().Where(note => note.FamilyId == family && note.Date == day)
            .OrderBy(note => note.CreatedAtUtc).ThenBy(note => note.Id).Take(take).ToListAsync(cancellationToken);
        return notes.Select(n => new CalendarTimelineNoteRecord(n.Id.Value, n.Text, n.Date, n.CreatedAtUtc)).ToArray();
    }
}
