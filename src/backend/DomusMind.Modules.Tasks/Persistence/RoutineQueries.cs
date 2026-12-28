using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Contracts.Tasks;
using DomusMind.Modules.Tasks.Contracts;

namespace DomusMind.Modules.Tasks.Persistence;

internal sealed class RoutineQueries(IQueryDispatcher queries) : IRoutineQueries
{
    public Task<RoutineListResponse> ListAsync(Guid familyId, Guid requestedByUserId, CancellationToken cancellationToken)
        => queries.Dispatch(new GetRoutinesByFamily.GetRoutinesByFamilyQuery(familyId, requestedByUserId), cancellationToken);
}
