using DomusMind.Contracts.Responsibilities;

namespace DomusMind.Modules.Responsibilities.Contracts;

/// <summary>Reads a household's Area responsibilities for the requesting user, through the dispatcher chain.</summary>
public interface IHouseholdResponsibilityReader
{
    /// <exception cref="ResponsibilitiesException">The user cannot access the household.</exception>
    Task<HouseholdAreasResponse> GetAreasAsync(Guid familyId, Guid requestedByUserId, bool archivedOnly,
        CancellationToken cancellationToken);

    /// <exception cref="ResponsibilitiesException">The user cannot access the household.</exception>
    Task<ResponsibilityVisibilityResponse> GetVisibilityAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken);
}
