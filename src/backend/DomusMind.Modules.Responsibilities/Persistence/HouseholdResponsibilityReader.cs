using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Responsibilities;
using DomusMind.Modules.Responsibilities.Contracts;

namespace DomusMind.Modules.Responsibilities.Persistence;

/// <summary>Runs the module queries through the dispatcher chain for callers that only see Contracts.</summary>
internal sealed class HouseholdResponsibilityReader(IQueryDispatcher queries) : IHouseholdResponsibilityReader
{
    public Task<HouseholdAreasResponse> GetAreasAsync(Guid familyId, Guid requestedByUserId, bool archivedOnly,
        CancellationToken cancellationToken)
        => queries.Dispatch(new GetHouseholdAreas.Query(familyId, requestedByUserId, archivedOnly), cancellationToken);

    public Task<ResponsibilityVisibilityResponse> GetVisibilityAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken)
        => queries.Dispatch(new GetResponsibilityVisibility.Query(familyId, requestedByUserId), cancellationToken);
}
