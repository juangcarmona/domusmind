using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;
using AreaAggregateId = DomusMind.Domain.Responsibilities.ResponsibilityDomainId;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Persistence;

/// <summary>Temporary core-backed adapter while Responsibilities is moved to its own context.</summary>
public sealed class ResponsibilityAreaReader(DomusMindDbContext db) : IResponsibilityAreaReader
{
    public Task<bool> ExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken) =>
        db.Set<ResponsibilityDomain>().AsNoTracking()
            .AnyAsync(x => x.FamilyId == FamilyId.From(familyId) &&
                x.Id == AreaAggregateId.From(areaId), cancellationToken);

    public async Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid familyId, CancellationToken cancellationToken) =>
        await db.Set<ResponsibilityDomain>().AsNoTracking()
            .Where(x => x.FamilyId == FamilyId.From(familyId))
            .ToDictionaryAsync(x => x.Id.Value, x => x.Name.Value, cancellationToken);

    public async Task<IReadOnlyList<MemberAreaAssignment>> GetAssignmentsAsync(
        Guid familyId, Guid memberId, CancellationToken cancellationToken)
    {
        var areas = await db.Set<ResponsibilityDomain>().AsNoTracking()
            .Where(x => x.FamilyId == FamilyId.From(familyId))
            .ToListAsync(cancellationToken);
        return areas
            .Where(x => x.PrimaryOwnerId?.Value == memberId ||
                x.SecondaryOwnerIds.Any(id => id.Value == memberId))
            .Select(x => new MemberAreaAssignment(x.Id.Value, x.Name.Value,
                x.PrimaryOwnerId?.Value == memberId ? "PrimaryOwner" : "SecondaryOwner"))
            .OrderBy(x => x.Name)
            .ToList();
    }

    public async Task<IReadOnlyList<ActiveArea>> GetActiveAsync(Guid familyId,
        IReadOnlyCollection<Guid>? areaIds, int limit, CancellationToken cancellationToken)
    {
        var query = db.Set<ResponsibilityDomain>().AsNoTracking()
            .Where(x => x.FamilyId == FamilyId.From(familyId) && !x.IsArchived);
        if (areaIds is not null)
        {
            var ids = areaIds.Select(AreaAggregateId.From).ToArray();
            query = query.Where(x => ids.Contains(x.Id));
        }
        var areas = await query.OrderBy(x => x.Id).Take(limit)
            .ToListAsync(cancellationToken);
        return areas.Select(x => new ActiveArea(x.Id.Value, x.Name.Value,
            x.PrimaryOwnerId?.Value)).ToList();
    }

    public async Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId,
        IReadOnlyCollection<Guid> areaIds, CancellationToken cancellationToken)
    {
        var ids = areaIds.Select(AreaAggregateId.From).ToArray();
        return await db.Set<ResponsibilityDomain>().AsNoTracking()
            .Where(x => x.FamilyId == FamilyId.From(familyId) && ids.Contains(x.Id))
            .Select(x => x.Id.Value).ToListAsync(cancellationToken);
    }
}
