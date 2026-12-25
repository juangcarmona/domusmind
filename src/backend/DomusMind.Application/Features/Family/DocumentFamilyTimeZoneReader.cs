using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Family;

public sealed class DocumentFamilyTimeZoneReader(IDomusMindDbContext db) : IDocumentFamilyTimeZoneReader
{
    public Task<string?> GetTimeZoneIdAsync(Guid familyId, CancellationToken ct) =>
        db.Set<Domain.Family.Family>().AsNoTracking()
            .Where(family => family.Id == FamilyId.From(familyId))
            .Select(family => family.TimeZoneId).SingleOrDefaultAsync(ct);
}
