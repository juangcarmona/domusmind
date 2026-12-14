using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public static class SharedListReadVisibility
{
    // Owning-source default-deny contract for household-group projections, before materialization.
    public static IQueryable<SharedList> ForHouseholdGroup(this IQueryable<SharedList> lists, FamilyId familyId)
        => lists.AsNoTracking().Where(x => x.FamilyId == familyId && x.Visibility == ListVisibility.Shared);
}
