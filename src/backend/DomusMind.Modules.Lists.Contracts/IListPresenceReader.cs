namespace DomusMind.Modules.Lists.Contracts;

public interface IListPresenceReader
{
    Task<bool> ExistsInFamilyAsync(Guid familyId, Guid listId, CancellationToken cancellationToken);
}
