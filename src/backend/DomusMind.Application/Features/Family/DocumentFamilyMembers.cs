using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family;

public sealed class DocumentFamilyMembers(IDomusMindDbContext db) : IDocumentFamilyMembers
{
    public IReadOnlyList<DocumentFamilyMember> GetMembers(Guid familyId) =>
        db.Set<Domain.Family.Family>().AsNoTracking()
            .Where(family => family.Id == FamilyId.From(familyId))
            .SelectMany(family => family.Members)
            .Select(member => new DocumentFamilyMember(member.Id.Value, member.AuthUserId,
                member.IsManager && member.Role == MemberRole.Adult))
            .ToArray();
}
