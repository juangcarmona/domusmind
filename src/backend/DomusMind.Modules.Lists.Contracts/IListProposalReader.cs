namespace DomusMind.Modules.Lists.Contracts;

public interface IListProposalReader
{
    Task<ListProposalSnapshot?> FindAsync(Guid familyId, Guid listId, bool includeArchived,
        CancellationToken cancellationToken);
}

public sealed record ListProposalSnapshot(IReadOnlyList<ListProposalItem> Items);

public sealed record ListProposalItem(Guid Id, string Name, string? Quantity, string? Note);
