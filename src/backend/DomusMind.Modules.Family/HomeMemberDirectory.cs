using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

/// <summary>
/// Answers the Operation module's question "is this account a linked member of that household, and as what" from the
/// household itself (ADR-0023 decision 3). A member is linked when an enabled account with access to the household is attached
/// to a person who is not a pet. The role comes from the person's record, never from the caller.
/// </summary>
internal sealed class HomeMemberDirectory(FamilyDbContext db, IFamilyAuthorizationService authorization, IAuthUserRepository users) : IHomeMembers
{
    public async Task<HomeMember?> FindLinkedAsync(Guid familyId, Guid userId, CancellationToken cancellationToken)
    {
        if (familyId == Guid.Empty || userId == Guid.Empty) return null;
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, cancellationToken)) return null;
        var statuses = await users.GetStatusByIdsAsync([userId], cancellationToken);
        if (!statuses.TryGetValue(userId, out var status) || status.IsDisabled) return null;

        var member = await db.Set<FamilyAggregate>().AsNoTracking().Where(x => x.Id == FamilyId.From(familyId))
            .SelectMany(x => x.Members).Where(x => x.AuthUserId == userId && x.Role != MemberRole.Pet)
            .Select(x => new { x.Id, IsAdult = x.Role == MemberRole.Adult, x.IsManager }).SingleOrDefaultAsync(cancellationToken);
        return member is null ? null : new HomeMember(member.Id.Value, member.IsAdult, member.IsManager);
    }
}
