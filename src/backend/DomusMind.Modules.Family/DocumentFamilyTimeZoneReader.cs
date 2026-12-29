using DomusMind.Domain.Family;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Modules.Family.Persistence;
using DomusMind.Modules.Lists.Contracts;
using Microsoft.EntityFrameworkCore;
using FamilyAggregate = DomusMind.Domain.Family.Family;

namespace DomusMind.Modules.Family;

internal sealed class DocumentFamilyTimeZoneReader(FamilyDbContext db) : IDocumentFamilyTimeZoneReader, IListTimeZoneReader
{
    public Task<string?> GetTimeZoneIdAsync(Guid familyId, CancellationToken ct) =>
        db.Set<FamilyAggregate>().AsNoTracking()
            .Where(family => family.Id == FamilyId.From(familyId))
            .Select(family => family.TimeZoneId).SingleOrDefaultAsync(ct);
}
