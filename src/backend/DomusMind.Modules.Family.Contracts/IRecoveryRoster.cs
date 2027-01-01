using System.Data.Common;

namespace DomusMind.Modules.Family.Contracts;

public interface IRecoveryRoster
{
    Task<IReadOnlyList<HouseholdMember>?> LockMembersAsync(Guid familyId, DbTransaction transaction, CancellationToken cancellationToken);
}
