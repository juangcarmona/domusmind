namespace DomusMind.Modules.Lists.Contracts;

public interface IAssistantListReader
{
    Task<IReadOnlyList<AssistantList>> GetListsAsync(Guid familyId, CancellationToken cancellationToken);

    Task<bool> IsActiveTargetAsync(Guid familyId, Guid listId, Guid? itemId,
        CancellationToken cancellationToken);
}

public sealed record AssistantList(Guid listId, string name, IReadOnlyList<AssistantListItem> items);

public sealed record AssistantListItem(Guid itemId, string name, string? quantity,
    string? note, bool checkedState);
