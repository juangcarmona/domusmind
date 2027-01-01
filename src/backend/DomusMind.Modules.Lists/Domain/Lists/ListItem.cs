using DomusMind.Application.Temporal;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists.ValueObjects;

namespace DomusMind.Domain.Lists;

/// <summary>
/// An individual item within a shared list.
/// Internal entity of the SharedList aggregate.
/// Items are polymorphic execution units supporting base, importance, and temporal capabilities.
/// </summary>
internal sealed class ListItem : Entity<ListItemId>
{
    public Guid? CreatedByMemberId { get; private set; }
    public ListItemName Name { get; private set; }
    public bool Checked { get; private set; }
    public string? Quantity { get; private set; }
    public string? Note { get; private set; }
    public int Order { get; private set; }
    public DateTime UpdatedAtUtc { get; private set; }
    /// <summary>Who made the last change, or null when it is not recorded.</summary>
    public MemberId? UpdatedByMemberId { get; private set; }

    public bool Importance { get; private set; }
    public DateOnly? DueDate { get; private set; }
    public DateTimeOffset? Reminder { get; private set; }
    public string? Repeat { get; private set; }

    /// <summary>The day on which the current repeat was set. The repeat starts on it when there is no due date.</summary>
    public DateOnly? RepeatSetOn { get; private set; }

    /// <summary>Optional area this item is associated with (lightweight item-level context, not list ownership).</summary>
    public Guid? ItemAreaId { get; private set; }
    /// <summary>Optional target member for this item (who it's for — lightweight metadata, not task ownership).</summary>
    public Guid? TargetMemberId { get; private set; }

    public bool HasTemporalData => DueDate.HasValue || Reminder.HasValue || Repeat is not null;

    private ListItem(
        ListItemId id,
        ListItemName name,
        string? quantity,
        string? note,
        int order,
        DateTime createdAtUtc)
        : base(id)
    {
        Name = name;
        Checked = false;
        Quantity = quantity;
        Note = note;
        Order = order;
        UpdatedAtUtc = createdAtUtc;
        Importance = false;
    }

    // Required by EF Core for materialization
    private ListItem() : base(default)
    {
        Name = null!;
    }

    internal static ListItem Create(
        ListItemId id,
        ListItemName name,
        string? quantity,
        string? note,
        int order,
        DateTime createdAtUtc, Guid? createdByMemberId = null)
        => new(id, name, quantity, note, order, createdAtUtc) { CreatedByMemberId = createdByMemberId };

    /// <summary>An item that was removed, as it was. Only the time of its last change is new.</summary>
    internal static ListItem PutBack(ListItemId id, ListItemName name, string? quantity, string? note, int order, bool isChecked,
        bool importance, DateOnly? dueDate, DateTimeOffset? reminder, string? repeat, DateOnly? repeatSetOn,
        Guid? itemAreaId, Guid? targetMemberId, DateTime now, Guid? createdByMemberId) =>
        new(id, name, quantity, note, order, now)
        {
            CreatedByMemberId = createdByMemberId,
            Checked = isChecked, Importance = importance, DueDate = dueDate, Reminder = reminder, Repeat = repeat,
            RepeatSetOn = repeatSetOn, ItemAreaId = itemAreaId, TargetMemberId = targetMemberId,
        };

    internal void Toggle(MemberId? updatedByMemberId, DateTime updatedAtUtc)
    {
        Checked = !Checked;
        UpdatedByMemberId = updatedByMemberId;
        UpdatedAtUtc = updatedAtUtc;
    }

    internal void Update(ListItemName name, string? quantity, string? note, DateTime updatedAtUtc, MemberId? updatedByMemberId = null)
    {
        Name = name;
        Quantity = quantity;
        Note = note;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByMemberId = updatedByMemberId;
    }

    internal void SetOrder(int order)
    {
        Order = order;
    }

    internal void SetImportance(bool importance, DateTime updatedAtUtc)
    {
        Importance = importance;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByMemberId = null;
    }

    /// <summary>
    /// Sets or clears selected temporal fields. Unspecified fields remain unchanged.
    /// All temporal fields are independently optional; repeat does not require due date.
    /// Returns whether this is the first time temporal data is being set (transition event).
    /// </summary>
    internal bool SetTemporal(
        DateOnly? dueDate,
        DateTimeOffset? reminder,
        string? repeat,
        DateTime updatedAtUtc,
        DateOnly today,
        bool clearDueDate,
        bool clearReminder,
        bool clearRepeat)
    {
        var wasTemporalBefore = HasTemporalData;

        if (clearDueDate) DueDate = null;
        else if (dueDate.HasValue) DueDate = dueDate;
        if (clearReminder) Reminder = null;
        else if (reminder.HasValue) Reminder = reminder;
        if (clearRepeat) (Repeat, RepeatSetOn) = (null, null);
        else if (repeat is not null && repeat != Repeat)
        {
            // An answer about the short months is not a different repeat, so it does not start it again.
            var sameDays = RepeatExpansion.Frequency(repeat) is "Monthly" or "Yearly" && RepeatExpansion.Frequency(repeat) == RepeatExpansion.Frequency(Repeat);
            (Repeat, RepeatSetOn) = (repeat, sameDays ? RepeatSetOn : today);
        }
        if ((DueDate ?? RepeatSetOn) is { } startsOn) Repeat = RepeatExpansion.WithoutUnusedAnswer(Repeat, startsOn);

        UpdatedAtUtc = updatedAtUtc;
        UpdatedByMemberId = null;

        return !wasTemporalBefore && HasTemporalData;
    }

    /// <summary>
    /// Clears all temporal fields atomically.
    /// Returns true if the item had temporal data before the clear.
    /// </summary>
    internal bool ClearTemporal(DateTime updatedAtUtc)
    {
        var hadTemporalData = HasTemporalData;
        DueDate = null;
        Reminder = null;
        Repeat = null;
        RepeatSetOn = null;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByMemberId = null;
        return hadTemporalData;
    }

    internal void SetContext(Guid? itemAreaId, Guid? targetMemberId, DateTime updatedAtUtc)
    {
        ItemAreaId = itemAreaId;
        TargetMemberId = targetMemberId;
        UpdatedAtUtc = updatedAtUtc;
        UpdatedByMemberId = null;
    }
}

