using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Modules.Lists;

/// <summary>Runs the Lists read use cases for other modules through the query dispatcher.</summary>
internal sealed class ListQueries(IQueryDispatcher queries) : IListQueries
{
    public Task<GetFamilyListsResponse> GetFamilyListsAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken) =>
        queries.Dispatch(new GetFamilyLists.Query(familyId, requestedByUserId), cancellationToken);

    public Task<GetListDetailResponse> GetListDetailAsync(Guid listId, Guid requestedByUserId,
        Guid? expectedFamilyId, CancellationToken cancellationToken) =>
        queries.Dispatch(new GetListDetail.Query(listId, requestedByUserId, expectedFamilyId), cancellationToken);
}
