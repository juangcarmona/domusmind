using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.ValueObjects;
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

    public Task<DateOnly?> FindMealPlanWeekStartAsync(Guid familyId, Guid mealPlanId,
        CancellationToken cancellationToken)
    {
        var id = MealPlanId.From(mealPlanId);
        var family = FamilyId.From(familyId);
        return db.Set<MealPlan>().AsNoTracking().Where(plan => plan.Id == id && plan.FamilyId == family)
            .Select(plan => (DateOnly?)plan.WeekStart).SingleOrDefaultAsync(cancellationToken);
    }
}
