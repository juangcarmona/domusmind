using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Family;

/// <summary>A household manager is an adult family member, linked to this user, who is marked as manager.</summary>
internal sealed class HouseholdManagerReader(FamilyDbContext db) : IHouseholdManagers
{
    public Task<bool> IsManagerAsync(Guid userId, CancellationToken cancellationToken = default) =>
        db.Families.AsNoTracking().SelectMany(f => f.Members)
            .AnyAsync(m => m.AuthUserId == userId && m.IsManager && m.Role == MemberRole.Adult, cancellationToken);
}
