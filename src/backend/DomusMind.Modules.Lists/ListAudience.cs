using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Modules.Lists;

internal static class ListAudience
{
    internal static async Task<IQueryable<SharedList>> VisibleListsAsync(this IHouseholdReader household,
        IQueryable<SharedList> lists, FamilyId family, Guid account, CancellationToken ct)
    {
        var shared = lists.ForHouseholdGroup(family);
        var viewer = await household.FindMemberByAccountAsync(family.Value, account, ct);
        if (viewer is null || viewer.Role == "Pet") return shared;

        var children = viewer.IsManager
            ? (await household.GetMembersAsync(family.Value, ct) ?? [])
                .Where(m => m.Role == "Child").Select(m => m.Id).ToArray()
            : [];
        return lists.Where(l => l.FamilyId == family && (l.Visibility == ListVisibility.Shared ||
            l.Visibility == ListVisibility.Private && l.CreatedByMemberId.HasValue &&
            (l.CreatedByMemberId == viewer.Id || l.PrivateAsChild && children.Contains(l.CreatedByMemberId.Value))));
    }

    internal static Task RequireReadAsync(this IHouseholdReader household, SharedList list, Guid account, CancellationToken ct) =>
        household.RequireAccessAsync(list, account, allowManager: true, ct);

    internal static Task RequireWriteAsync(this IHouseholdReader household, SharedList list, Guid account, CancellationToken ct) =>
        household.RequireAccessAsync(list, account, allowManager: false, ct);

    private static async Task RequireAccessAsync(this IHouseholdReader household, SharedList list, Guid account,
        bool allowManager, CancellationToken ct)
    {
        if (list.Visibility == ListVisibility.Shared) return;
        if (list.Visibility == ListVisibility.Private && list.CreatedByMemberId is { } creator)
        {
            var viewer = await household.FindMemberByAccountAsync(list.FamilyId.Value, account, ct);
            if (viewer is not null && viewer.Role != "Pet" && viewer.Id == creator) return;
            if (allowManager && list.PrivateAsChild && viewer is { IsManager: true } &&
                await household.FindMemberAsync(list.FamilyId.Value, creator, ct) is { Role: "Child" }) return;
        }
        throw new ListException(ListErrorCode.ListNotFound, "Shared list not found.");
    }
}
