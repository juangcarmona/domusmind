namespace DomusMind.Modules.Lists.Contracts;

/// <summary>Writes other modules may request from Lists. Each call is one Lists use case with its own authorization.</summary>
public interface IListWriter
{
    Task<AddItemToListResponse> AddItemAsync(Guid listId, string name, string? quantity, string? note,
        Guid? addedByMemberId, Guid requestedByUserId, Guid? expectedFamilyId, CancellationToken cancellationToken);

    Task<ToggleListItemResponse> SetItemCheckedAsync(Guid listId, Guid itemId, bool isChecked,
        Guid requestedByUserId, CancellationToken cancellationToken);

    Task<CreateListResponse> CreateListAsync(Guid familyId, string name, string? kind, Guid requestedByUserId,
        CancellationToken cancellationToken);

    Task<RemovedListItem> RemoveItemAsync(Guid listId, Guid itemId, Guid requestedByUserId, CancellationToken cancellationToken);

    /// <summary>Puts a removed product back in its place, with everything it had.</summary>
    Task PutBackItemAsync(Guid listId, RemovedListItem item, Guid requestedByUserId, CancellationToken cancellationToken);

    Task DeleteListAsync(Guid listId, Guid requestedByUserId, CancellationToken cancellationToken);
}
