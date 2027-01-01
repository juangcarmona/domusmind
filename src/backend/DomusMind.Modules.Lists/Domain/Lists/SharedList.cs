using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Lists.Events;
using DomusMind.Domain.Lists.ValueObjects;

namespace DomusMind.Domain.Lists;

/// <summary>
/// Aggregate root for the Shared Lists bounded context.
/// Represents a persistent reusable shared checklist owned by a family.
/// </summary>
internal sealed class SharedList : AggregateRoot<ListId>
{
    private readonly List<ListItem> _items = [];

    public Guid? CreatedByMemberId { get; private set; }
    public FamilyId FamilyId { get; private set; }
    public ListName Name { get; private set; }
    public ListKind Kind { get; private set; }
    /// <summary>Nullable hex color string (e.g. "#A9BCF5"). Null means no color override.</summary>
    public string? Color { get; private set; }
    public ResponsibilityDomainId? AreaId { get; private set; }
    public string? LinkedEntityType { get; private set; }
    public Guid? LinkedEntityId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public long Version { get; private set; } = 1;

    public bool IsArchived { get; private set; }

    public ListVisibility Visibility { get; private set; } = ListVisibility.Shared;

    // A later change from Adult to Child must never open an earlier private list.
    public bool PrivateAsChild { get; private set; }

    public void SetPrivacy(bool isPrivate, bool creatorIsChild)
    {
        EnsureActive();
        var visibility = isPrivate ? ListVisibility.Private : ListVisibility.Shared;
        if (Visibility == visibility) return;
        Visibility = visibility;
        PrivateAsChild = isPrivate && creatorIsChild;
        Touch();
    }

    public IReadOnlyCollection<ListItem> Items => _items.AsReadOnly();

    private SharedList(
        ListId id,
        FamilyId familyId,
        ListName name,
        ListKind kind,
        ResponsibilityDomainId? areaId,
        string? linkedEntityType,
        Guid? linkedEntityId,
        DateTime createdAtUtc)
        : base(id)
    {
        FamilyId = familyId;
        Name = name;
        Kind = kind;
        AreaId = areaId;
        LinkedEntityType = linkedEntityType;
        LinkedEntityId = linkedEntityId;
        CreatedAtUtc = createdAtUtc;
        IsArchived = false;
        Version = 1;
    }

    // Required by EF Core for materialization
    private SharedList() : base(default)
    {
        Name = null!;
        Kind = null!;
    }

    public static SharedList Create(
        ListId id,
        FamilyId familyId,
        ListName name,
        ListKind kind,
        ResponsibilityDomainId? areaId,
        string? linkedEntityType,
        Guid? linkedEntityId,
        DateTime createdAtUtc, Guid? createdByMemberId = null)
    {
        var list = new SharedList(id, familyId, name, kind, areaId, linkedEntityType, linkedEntityId, createdAtUtc);
        list.CreatedByMemberId = createdByMemberId;
        list.RaiseDomainEvent(new ListCreated(
            Guid.NewGuid(), id.Value, familyId.Value, name.Value, kind.Value, createdAtUtc));
        return list;
    }

    public ListItem AddItem(
        ListItemId itemId,
        ListItemName name,
        string? quantity,
        string? note,
        DateTime now, Guid? createdByMemberId = null)
    {
        EnsureActive();

        var order = _items.Count == 0 ? 1 : _items.Max(i => i.Order) + 1;
        var item = ListItem.Create(itemId, name, quantity, note, order, now, createdByMemberId);
        _items.Add(item);
        Touch();

        RaiseDomainEvent(new ListItemAdded(
            Guid.NewGuid(), Id.Value, itemId.Value, name.Value, order, now));

        return item;
    }

    public ListItem ToggleItem(
        ListItemId itemId,
        MemberId? updatedByMemberId,
        DateTime now)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        item.Toggle(updatedByMemberId, now);
        Touch();

        RaiseDomainEvent(new ListItemToggled(
            Guid.NewGuid(), Id.Value, itemId.Value, item.Checked, now));

        return item;
    }

    public ListItem UpdateItem(
        ListItemId itemId,
        ListItemName name,
        string? quantity,
        string? note,
        DateTime now,
        MemberId? updatedByMemberId = null)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        item.Update(name, quantity, note, now, updatedByMemberId);
        Touch();

        RaiseDomainEvent(new ListItemUpdated(
            Guid.NewGuid(), Id.Value, itemId.Value, name.Value, quantity, note, now));

        return item;
    }

    public ListItem RemoveItem(ListItemId itemId, DateTime now)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        _items.Remove(item);
        Touch();

        RaiseDomainEvent(new ListItemRemoved(
            Guid.NewGuid(), Id.Value, itemId.Value, now));

        return item;
    }

    /// <summary>Puts a removed item back in its place. The items that took the place since then move down.</summary>
    public void PutBack(ListItem item, DateTime now)
    {
        EnsureActive();
        if (_items.Any(other => other.Id == item.Id))
            throw new InvalidOperationException($"Item '{item.Id.Value}' is already in this list.");

        if (_items.Any(other => other.Order == item.Order))
            foreach (var other in _items.Where(other => other.Order >= item.Order)) other.SetOrder(other.Order + 1);
        _items.Add(item);
        Touch();

        RaiseDomainEvent(new ListItemAdded(
            Guid.NewGuid(), Id.Value, item.Id.Value, item.Name.Value, item.Order, now));
    }

    public void LinkToEntity(string entityType, Guid entityId, DateTime now)
    {
        EnsureActive();

        LinkedEntityType = entityType;
        LinkedEntityId = entityId;
        Touch();
        RaiseDomainEvent(new ListLinked(Guid.NewGuid(), Id.Value, entityType, entityId, now));
    }

    public void Unlink(DateTime now)
    {
        EnsureActive();

        LinkedEntityType = null;
        LinkedEntityId = null;
        Touch();
        RaiseDomainEvent(new ListUnlinked(Guid.NewGuid(), Id.Value, now));
    }

    public void Rename(ListName newName, DateTime now)
    {
        EnsureActive();

        Name = newName;
        Touch();
        RaiseDomainEvent(new ListRenamed(Guid.NewGuid(), Id.Value, newName.Value, now));
    }

    /// <summary>
    /// Updates list-level metadata. Any combination of fields may be provided.
    /// Fields left null are not changed. Updating metadata does not affect list semantics
    /// or its item model.
    /// </summary>
    public void UpdateMetadata(
        ListName? newName,
        ResponsibilityDomainId? newAreaId,
        bool clearArea,
        string? newLinkedEntityType,
        Guid? newLinkedEntityId,
        bool clearLink,
        ListKind? newKind,
        DateTime now)
    {
        EnsureActive();

        Touch();
        if (newName is not null)
        {
            Name = newName;
            RaiseDomainEvent(new ListRenamed(Guid.NewGuid(), Id.Value, newName.Value, now));
        }

        if (clearArea)
            AreaId = null;
        else if (newAreaId is not null)
            AreaId = newAreaId;

        if (clearLink)
        {
            LinkedEntityType = null;
            LinkedEntityId = null;
            RaiseDomainEvent(new ListUnlinked(Guid.NewGuid(), Id.Value, now));
        }
        else if (newLinkedEntityType is not null && newLinkedEntityId.HasValue)
        {
            LinkedEntityType = newLinkedEntityType;
            LinkedEntityId = newLinkedEntityId;
            RaiseDomainEvent(new ListLinked(Guid.NewGuid(), Id.Value, newLinkedEntityType, newLinkedEntityId.Value, now));
        }

        if (newKind is not null)
            Kind = newKind;
    }

    public void SetColor(string? color, DateTime now)
    {
        EnsureActive();

        Color = color;
        Touch();
    }

    public void Delete(DateTime now)
    {
        Touch();
        RaiseDomainEvent(new ListDeleted(Guid.NewGuid(), Id.Value, now));
    }

    public ListItem SetItemContext(
        ListItemId itemId,
        Guid? itemAreaId,
        Guid? targetMemberId,
        DateTime now)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        item.SetContext(itemAreaId, targetMemberId, now);
        Touch();
        return item;
    }

    public void Archive(DateTime now)
    {
        if (IsArchived)
            throw new InvalidOperationException("List is already archived.");

        IsArchived = true;
        Touch();
        RaiseDomainEvent(new ListArchived(Guid.NewGuid(), Id.Value, now));
    }

    public void Restore(DateTime now)
    {
        if (!IsArchived)
            throw new InvalidOperationException("List is not archived.");

        IsArchived = false;
        Touch();
        RaiseDomainEvent(new ListRestored(Guid.NewGuid(), Id.Value, now));
    }

    /// <summary>
    /// Reorders items within the list. The provided list must contain
    /// exactly all item IDs belonging to this list in the desired order.
    /// Order is for human scanning convenience and carries no semantic meaning.
    /// </summary>
    public void ReorderItems(IReadOnlyList<ListItemId> orderedItemIds, DateTime now)
    {
        EnsureActive();

        if (orderedItemIds.Count != _items.Count)
            throw new ArgumentException(
                $"Reorder payload must include exactly all {_items.Count} items.");

        var distinctIds = orderedItemIds.ToHashSet();
        if (distinctIds.Count != orderedItemIds.Count)
            throw new ArgumentException("Duplicate item IDs in reorder payload.");

        foreach (var item in _items)
        {
            if (!distinctIds.Contains(item.Id))
                throw new InvalidOperationException(
                    $"Item '{item.Id.Value}' is missing from the reorder payload.");
        }

        for (var i = 0; i < orderedItemIds.Count; i++)
        {
            var item = _items.Single(it => it.Id == orderedItemIds[i]);
            item.SetOrder(i + 1);
        }
        Touch();

        var entries = orderedItemIds
            .Select((id, i) => new ItemOrderEntry(id.Value, i + 1))
            .ToList();
        RaiseDomainEvent(new ListItemsReordered(Guid.NewGuid(), Id.Value, entries, now));
    }

    /// <summary>Count of items that are not yet checked.</summary>
    public int UncheckedCount => _items.Count(i => !i.Checked);

    public ListItem SetItemImportance(ListItemId itemId, bool importance, DateTime now)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        item.SetImportance(importance, now);
        Touch();

        RaiseDomainEvent(new ListItemImportanceSet(
            Guid.NewGuid(), Id.Value, itemId.Value, importance, now));

        return item;
    }

    /// <summary>
    /// Sets temporal fields (dueDate, reminder, repeat) on an item.
    /// At least one field must be provided or explicitly cleared.
    /// All three fields are independently optional — repeat does not require dueDate.
    /// </summary>
    public ListItem SetItemTemporal(
        ListItemId itemId,
        DateOnly? dueDate,
        DateTimeOffset? reminder,
        string? repeat,
        DateTime now,
        bool clearDueDate = false,
        bool clearReminder = false,
        bool clearRepeat = false,
        DateOnly? today = null)
    {
        EnsureActive();

        if ((clearDueDate && dueDate.HasValue)
            || (clearReminder && reminder.HasValue)
            || (clearRepeat && repeat is not null))
            throw new ArgumentException("A temporal field cannot be set and cleared in the same operation.");

        if (dueDate is null && reminder is null && repeat is null
            && !clearDueDate && !clearReminder && !clearRepeat)
            throw new ArgumentException(
                "At least one temporal field must be set or explicitly cleared.");

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        var hadTemporalData = item.HasTemporalData;
        var isFirstTemporalSet = item.SetTemporal(
            dueDate, reminder, repeat, now, today ?? DateOnly.FromDateTime(now), clearDueDate, clearReminder, clearRepeat);
        Touch();

        if (hadTemporalData && !item.HasTemporalData)
        {
            RaiseDomainEvent(new ListItemScheduled(
                Guid.NewGuid(), Id.Value, itemId.Value, null, null, null, now));
        }
        else if (isFirstTemporalSet)
        {
            RaiseDomainEvent(new ListItemScheduled(
                Guid.NewGuid(), Id.Value, itemId.Value,
                item.DueDate, item.Reminder, item.Repeat, now));
        }
        else
        {
            RaiseDomainEvent(new ListItemUpdated(
                Guid.NewGuid(), Id.Value, itemId.Value,
                item.Name.Value, item.Quantity, item.Note, now));
        }

        return item;
    }

    /// <summary>
    /// Clears all temporal fields from an item atomically.
    /// Emits ListItemScheduled (with nulls) to signal Agenda projection invalidation.
    /// </summary>
    public ListItem ClearItemTemporal(ListItemId itemId, DateTime now)
    {
        EnsureActive();

        var item = _items.FirstOrDefault(i => i.Id == itemId)
            ?? throw new InvalidOperationException($"Item '{itemId.Value}' does not exist in this list.");

        var hadTemporalData = item.ClearTemporal(now);
        if (hadTemporalData)
            Touch();

        if (hadTemporalData)
        {
            RaiseDomainEvent(new ListItemScheduled(
                Guid.NewGuid(), Id.Value, itemId.Value,
                null, null, null, now));
        }

        return item;
    }

    /// <summary>Forgets an Area that was archived, for the list and for its items. Nobody edits the list, so an archived one forgets it too.</summary>
    public void ForgetArea(ResponsibilityDomainId areaId, DateTime now)
    {
        var items = _items.Where(item => item.ItemAreaId == areaId.Value).ToList();
        if (AreaId != areaId && items.Count == 0) return;

        if (AreaId == areaId) AreaId = null;
        foreach (var item in items) item.SetContext(null, item.TargetMemberId, now);
        Touch();
        RaiseDomainEvent(new ListAreaCleared(Guid.NewGuid(), Id.Value, FamilyId.Value, areaId.Value, now));
    }

    /// <summary>An archived list and its items stay as they were until it is restored.</summary>
    private void EnsureActive()
    {
        if (IsArchived)
            throw new InvalidOperationException("An archived list cannot change.");
    }

    private void Touch() => Version++;
}
