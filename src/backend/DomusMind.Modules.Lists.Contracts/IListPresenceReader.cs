namespace DomusMind.Modules.Lists.Contracts;

public interface IListPresenceReader
{
    Task<bool> CanWriteAsync(Guid familyId, Guid listId, Guid account, CancellationToken cancellationToken);
    Task<bool> CanReadAllAsync(Guid familyId, Guid[] listIds, Guid account, CancellationToken cancellationToken, bool allowDeleted = false);
}
