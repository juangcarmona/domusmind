namespace DomusMind.Modules.Lists.Contracts;

/// <summary>Household list reads that other modules (for example the MCP read tools) request from Lists.</summary>
public interface IListQueries
{
    Task<GetFamilyListsResponse> GetFamilyListsAsync(Guid familyId, Guid requestedByUserId,
        CancellationToken cancellationToken);

    Task<GetListDetailResponse> GetListDetailAsync(Guid listId, Guid requestedByUserId, Guid? expectedFamilyId,
        CancellationToken cancellationToken);
}
