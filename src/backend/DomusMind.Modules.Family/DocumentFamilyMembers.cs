using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Family.Persistence;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal sealed class DocumentFamilyMembers(FamilyDbContext db) : IDocumentFamilyMembers
{
    public IReadOnlyList<DocumentFamilyMember> GetMembers(Guid familyId) =>
        db.Set<FamilyAggregate>().AsNoTracking()
            .Where(family => family.Id == FamilyId.From(familyId))
            .SelectMany(family => family.Members)
            .Select(member => new DocumentFamilyMember(member.Id.Value, member.AuthUserId,
                member.IsManager && member.Role == MemberRole.Adult))
            .ToArray();
}
