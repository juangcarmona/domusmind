namespace DomusMind.Modules.Lists.Contracts;

public sealed record HouseholdListHeader(Guid Id, string Name);

public sealed record HouseholdListItemRow(Guid ListId, string ListName, string Name, bool Checked, string? Quantity,
    int Order);

public sealed record HouseholdDatedItem(Guid ListId, string ListName, string Name, DateOnly? DueDate,
    DateTimeOffset? Reminder, string? Repeat, DateOnly RepeatStartsOn);

/// <summary>Reads shared household lists inside an authorized scope. A null id set means every shared list.</summary>
public interface IHouseholdListReader
{
    Task<IReadOnlyList<HouseholdListHeader>> ReadHeadersAsync(Guid familyId, IReadOnlyCollection<Guid>? allowedIds,
        bool shoppingOnly, bool orderByName, int take, CancellationToken cancellationToken);

    Task<IReadOnlyList<HouseholdListItemRow>> ReadItemsAsync(Guid familyId, IReadOnlyCollection<Guid>? allowedIds,
        IReadOnlyCollection<Guid> listIds, bool shoppingOnly, bool uncheckedOnly, int take,
        CancellationToken cancellationToken);

    Task<IReadOnlyList<HouseholdDatedItem>> ReadDatedItemsAsync(Guid familyId, IReadOnlyCollection<Guid>? allowedIds,
        DateOnly from, DateOnly to, DateTimeOffset fromUtc, DateTimeOffset untilUtc, int take,
        CancellationToken cancellationToken);
}
