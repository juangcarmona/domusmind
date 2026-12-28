namespace DomusMind.Modules.Lists.Contracts;

public interface ISharedListCatalogReader
{
    Task<IReadOnlyList<SharedListCatalogItem>> ReadVisibleActiveAsync(Guid familyId, int limit,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<Guid>> FilterVisibleIdsAsync(Guid familyId, IReadOnlyCollection<Guid> candidates,
        CancellationToken cancellationToken);
}

public sealed record SharedListCatalogItem(Guid Id, string Name);
