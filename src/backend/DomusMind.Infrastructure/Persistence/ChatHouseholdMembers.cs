using DomusMind.Domain.Family;
using DomusMind.Modules.Chats.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Family-owned member data for Chats, read without tracking.</summary>
public sealed class ChatHouseholdMembers(DomusMindDbContext db) : IChatHouseholdMembers
{
    public async Task<IReadOnlyList<ChatHouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken cancellationToken)
    {
        var family = await db.Set<Domain.Family.Family>().AsNoTracking().Include(f => f.Members)
            .SingleOrDefaultAsync(f => f.Id == FamilyId.From(familyId), cancellationToken);
        return family?.Members.Select(m => new ChatHouseholdMember(m.Id.Value, m.AuthUserId, m.DisplayName, m.IsManager)).ToList();
    }
}
