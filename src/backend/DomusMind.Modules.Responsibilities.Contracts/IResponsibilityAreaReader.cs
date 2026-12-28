namespace DomusMind.Modules.Responsibilities.Contracts;

/// <summary>Reads Area identity and display data without exposing its persistence model.</summary>
public interface IResponsibilityAreaReader
{
    Task<bool> ExistsAsync(Guid familyId, Guid areaId, CancellationToken cancellationToken);

    Task<IReadOnlyDictionary<Guid, string>> GetNamesAsync(Guid familyId, CancellationToken cancellationToken);

    Task<IReadOnlyList<MemberAreaAssignment>> GetAssignmentsAsync(
        Guid familyId, Guid memberId, CancellationToken cancellationToken);

    Task<IReadOnlyList<ActiveArea>> GetActiveAsync(Guid familyId,
        IReadOnlyCollection<Guid>? areaIds, int limit, CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Guid>> GetExistingIdsAsync(Guid familyId,
        IReadOnlyCollection<Guid> areaIds, CancellationToken cancellationToken);
}

public sealed record MemberAreaAssignment(Guid AreaId, string Name, string Role);

public sealed record ActiveArea(Guid Id, string Name, Guid? PrimaryOwnerId);
