using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Lists;

public static class SharedListReadVisibility
{
    public static IQueryable<SharedList> OfShoppingKind(this IQueryable<SharedList> lists)
    {
        var shopping = ListKind.Create("shopping");
        var legacyShopping = ListKind.Create("Shopping");
        return lists.Where(x => x.Kind == shopping || x.Kind == legacyShopping);
    }

    // Owning-source default-deny contract for household-group projections, before materialization.
    public static IQueryable<SharedList> ForHouseholdGroup(this IQueryable<SharedList> lists, FamilyId familyId)
        => lists.AsNoTracking().Where(x => x.FamilyId == familyId && x.Visibility == ListVisibility.Shared);
}
