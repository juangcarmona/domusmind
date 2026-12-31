using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Lists.Contracts;

namespace DomusMind.Modules.Lists;

/// <summary>Runs the Lists use cases for other modules through the command dispatcher.</summary>
internal sealed class ListWriter(ICommandDispatcher commands) : IListWriter
{
    public Task<AddItemToListResponse> AddItemAsync(Guid listId, string name, string? quantity, string? note,
        Guid? addedByMemberId, Guid requestedByUserId, Guid? expectedFamilyId, CancellationToken cancellationToken) =>
        commands.Dispatch(new AddItemToList.Command(listId, name, quantity, note, addedByMemberId,
            requestedByUserId, expectedFamilyId), cancellationToken);

    public Task<ToggleListItemResponse> SetItemCheckedAsync(Guid listId, Guid itemId, bool isChecked,
        Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new ToggleListItem.Command(listId, itemId, requestedByUserId, isChecked),
            cancellationToken);

    public Task<CreateListResponse> CreateListAsync(Guid familyId, string name, string? kind,
        Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new CreateList.Command(familyId, name, kind, null, null, requestedByUserId),
            cancellationToken);

    public Task<RemovedListItem> RemoveItemAsync(Guid listId, Guid itemId, Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new RemoveListItem.Command(listId, itemId, requestedByUserId), cancellationToken);

    public Task PutBackItemAsync(Guid listId, RemovedListItem item, Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new PutBackListItem.Command(listId, item, requestedByUserId), cancellationToken);

    public Task DeleteListAsync(Guid listId, Guid requestedByUserId, CancellationToken cancellationToken) =>
        commands.Dispatch(new DeleteList.Command(listId, requestedByUserId), cancellationToken);
}
