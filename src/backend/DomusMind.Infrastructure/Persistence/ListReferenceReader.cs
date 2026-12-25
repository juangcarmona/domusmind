using DomusMind.Domain.Family;
using DomusMind.Domain.MealPlanning.Entities;
using DomusMind.Domain.MealPlanning.ValueObjects;
using DomusMind.Modules.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

public sealed class ListReferenceReader(DomusMindDbContext db) : IListReferenceReader
{
    public Task<DateOnly?> FindMealPlanWeekStartAsync(Guid familyId, Guid mealPlanId,
        CancellationToken cancellationToken)
    {
        var id = MealPlanId.From(mealPlanId);
        var family = FamilyId.From(familyId);
        return db.Set<MealPlan>().AsNoTracking().Where(plan => plan.Id == id && plan.FamilyId == family)
            .Select(plan => (DateOnly?)plan.WeekStart).SingleOrDefaultAsync(cancellationToken);
    }
}
