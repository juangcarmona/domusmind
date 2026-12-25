using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>
/// The production member read grant (BR-HOME-ACCESS): the account is a linked member of the household that asks, and a
/// household manager has opened this home to that household. Entity classification and restriction are checked where the
/// entity is chosen. Household facts come through <see cref="IHomeMembers"/>, never from family tables.
/// </summary>
internal sealed class FamilyMemberReadGrant(IHomeMembers members, Func<OperationDbContext> contextFactory) : IHomeMemberReadGrant
{
    public async Task<bool> IsAllowedAsync(HomeCaller caller, Guid homeId, CancellationToken cancellationToken)
    {
        if (caller.FamilyId == Guid.Empty || caller.UserId == Guid.Empty || homeId == Guid.Empty) return false;
        if (await members.FindLinkedAsync(caller.FamilyId, caller.UserId, cancellationToken) is null) return false;
        await using var db = contextFactory();
        return await db.HomeAssistantConnections.AsNoTracking()
            .AnyAsync(x => x.HomeId == homeId && x.AssignedFamilyId == caller.FamilyId && x.OpenedToFamily && x.OpenedFamilyId == caller.FamilyId, cancellationToken);
    }
}
