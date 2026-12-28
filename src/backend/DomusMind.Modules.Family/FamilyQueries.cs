using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Family;
using DomusMind.Modules.Family.Contracts;

namespace DomusMind.Modules.Family;

/// <summary>Contracts port for authorized household reads; each call runs the Family query through the dispatcher.</summary>
internal sealed class FamilyQueries(IQueryDispatcher queries) : IFamilyQueries
{
    public Task<FamilyResponse> GetFamilyAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken)
        => queries.Dispatch(new GetFamily.GetFamilyQuery(familyId, requestedByUserId), cancellationToken);

    public Task<FamilyResponse> GetMyFamilyAsync(Guid requestedByUserId, CancellationToken cancellationToken)
        => queries.Dispatch(new GetMyFamily.GetMyFamilyQuery(requestedByUserId), cancellationToken);

    public Task<IReadOnlyCollection<MemberDirectoryItemResponse>> GetMembersAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken)
        => queries.Dispatch(new GetFamilyMembers.GetFamilyMembersQuery(familyId, requestedByUserId), cancellationToken);

    public Task<HouseholdTimelineResponse> GetHouseholdTimelineAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken)
        => queries.Dispatch(new GetHouseholdTimeline.GetHouseholdTimelineQuery(familyId, requestedByUserId), cancellationToken);
}
