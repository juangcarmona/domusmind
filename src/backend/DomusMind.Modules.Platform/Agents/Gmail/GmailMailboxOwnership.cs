using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Platform.Agents.Gmail;

internal sealed record GmailOwner(Guid HouseholdId, Guid MemberId, Guid AccountId);

internal sealed class GmailMailboxOwnership(PlatformDbContext db, IUserFamilyAccessReader access, IHouseholdReader members)
{
    internal async Task<GmailOwner?> FindAdultAsync(Guid accountId, CancellationToken ct)
    {
        if (await access.GetFamilyIdForUserAsync(accountId, ct) is not { } householdId ||
            await members.FindMemberByAccountAsync(householdId, accountId, ct) is not { Role: "Adult" } member)
            return null;

        return new GmailOwner(householdId, member.Id, accountId);
    }

    internal IQueryable<GmailMailbox> Mailboxes(GmailOwner owner) =>
        db.Set<GmailMailbox>().Where(row => row.HouseholdId == owner.HouseholdId
            && row.MemberId == owner.MemberId && row.OwnerAccountId == owner.AccountId);
}
