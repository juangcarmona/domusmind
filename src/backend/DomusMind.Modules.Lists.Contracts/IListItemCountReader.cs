namespace DomusMind.Modules.Lists.Contracts;

public interface IListItemCountReader
{
    Task<int> CountAsync(Guid listId, CancellationToken cancellationToken);
}
