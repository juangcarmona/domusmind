namespace DomusMind.Modules.Lists.Contracts;

public interface ITemporalListReader
{
    Task<IReadOnlyList<TemporalListItem>> ReadAsync(Guid familyId, CancellationToken cancellationToken,
        Guid? privateOwner = null, bool childListsOnly = false);
}

public interface ISharedTemporalListReader
{
    Task<IReadOnlyList<TemporalListItem>> ReadSharedAsync(Guid familyId, CancellationToken cancellationToken);
}

public sealed record TemporalListItem(
    Guid ListId,
    string ListName,
    string? ListColor,
    Guid ItemId,
    string Title,
    string? Note,
    bool Checked,
    bool Importance,
    DateOnly? DueDate,
    DateTimeOffset? Reminder,
    string? Repeat,
    Guid? ItemAreaId,
    Guid? TargetMemberId,
    DateOnly? RepeatSetOn,
    bool IsPrivate = false)
{
    /// <summary>The first day of the repeat: the due date, or the day on which the repeat was set.</summary>
    public DateOnly RepeatStartsOn => DueDate ?? RepeatSetOn ?? default;
}
