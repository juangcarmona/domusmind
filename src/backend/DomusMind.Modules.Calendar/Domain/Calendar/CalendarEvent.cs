using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Calendar.Events;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Shared;

namespace DomusMind.Domain.Calendar;

internal sealed class CalendarEvent : AggregateRoot<CalendarEventId>
{
    private readonly List<MemberId> _participantIds = [];
    private readonly List<int> _reminderOffsets = [];
    private readonly List<int> _ownTimeReminders = [];

    public FamilyId FamilyId { get; private set; }
    public EventTitle Title { get; private set; }
    public string? Description { get; private set; }
    public EventTime Time { get; private set; }
    public HexColor Color { get; private set; }
    public EventStatus Status { get; private set; }
    public ResponsibilityDomainId? AreaId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>Who created the Plan. Unknown for the Plans from before this was recorded.</summary>
    public MemberId? CreatedByMemberId { get; private set; }

    public IReadOnlyCollection<MemberId> ParticipantIds => _participantIds.AsReadOnly();
    public IReadOnlyCollection<int> ReminderOffsets => _reminderOffsets.AsReadOnly();

    /// <summary>The offsets that an adult chose to send at their own time, also in quiet hours.</summary>
    public IReadOnlyCollection<int> OwnTimeReminders => _ownTimeReminders.AsReadOnly();

    private CalendarEvent(
        CalendarEventId id,
        FamilyId familyId,
        EventTitle title,
        string? description,
        EventTime time,
        HexColor color,
        ResponsibilityDomainId? areaId,
        DateTime createdAtUtc,
        MemberId? createdBy)
        : base(id)
    {
        FamilyId = familyId;
        Title = title;
        Description = description;
        Time = time;
        Color = color;
        AreaId = areaId;
        Status = EventStatus.Scheduled;
        CreatedAtUtc = createdAtUtc;
        CreatedByMemberId = createdBy;
    }

    public static CalendarEvent Create(
        CalendarEventId id,
        FamilyId familyId,
        EventTitle title,
        string? description,
        EventTime time,
        HexColor color,
        ResponsibilityDomainId? areaId,
        DateTime? createdAtUtc = null,
        MemberId? createdBy = null)
    {
        var effectiveCreatedAtUtc = createdAtUtc ?? DateTime.UtcNow;
        var calendarEvent = new CalendarEvent(id, familyId, title, description, time, color, areaId, effectiveCreatedAtUtc, createdBy);
        calendarEvent.RaiseDomainEvent(new EventScheduled(
            Guid.NewGuid(), id.Value, familyId.Value, title.Value, time, effectiveCreatedAtUtc));
        return calendarEvent;
    }

    public static CalendarEvent Create(
        CalendarEventId id,
        FamilyId familyId,
        EventTitle title,
        string? description,
        EventTime time,
        HexColor color,
        DateTime? createdAtUtc = null)
        => Create(id, familyId, title, description, time, color, null, createdAtUtc);

    public void Reschedule(EventTime newTime)
    {
        EnsureNotCancelled("reschedule");

        Time = newTime;

        RaiseDomainEvent(new EventRescheduled(
            Guid.NewGuid(), Id.Value, newTime, DateTime.UtcNow));
    }

    public void Edit(EventTitle newTitle, string? newDescription)
    {
        EnsureNotCancelled("edit");

        Title = newTitle;
        Description = string.IsNullOrWhiteSpace(newDescription) ? null : newDescription.Trim();
    }

    public void Repaint(HexColor newColor)
    {
        EnsureNotCancelled("repaint");

        Color = newColor;
    }

    public void Cancel()
    {
        if (Status == EventStatus.Cancelled)
            throw new CalendarEventAlreadyCancelledException("Event is already cancelled.");

        Status = EventStatus.Cancelled;

        RaiseDomainEvent(new EventCancelled(
            Guid.NewGuid(), Id.Value, DateTime.UtcNow));
    }

    public void AddParticipant(MemberId memberId)
    {
        EnsureNotCancelled("add participants to");

        if (_participantIds.Contains(memberId))
            throw new InvalidOperationException(
                $"Member '{memberId.Value}' is already a participant of this event.");

        _participantIds.Add(memberId);

        RaiseDomainEvent(new EventParticipantAdded(
            Guid.NewGuid(), Id.Value, memberId.Value, DateTime.UtcNow));
    }

    public void RemoveParticipant(MemberId memberId)
    {
        EnsureNotCancelled("remove participants from");

        if (!_participantIds.Contains(memberId))
            throw new InvalidOperationException(
                $"Member '{memberId.Value}' is not a participant of this event.");

        _participantIds.Remove(memberId);

        RaiseDomainEvent(new EventParticipantRemoved(
            Guid.NewGuid(), Id.Value, memberId.Value, DateTime.UtcNow));
    }

    public void AddReminder(int minutesBefore, bool atItsOwnTime = false)
    {
        EnsureNotCancelled("add reminders to");

        if (minutesBefore <= 0)
            throw new InvalidOperationException("Reminder offset must be greater than zero.");

        if (_reminderOffsets.Contains(minutesBefore))
            throw new InvalidOperationException(
                $"A reminder with offset {minutesBefore} minutes already exists for this event.");

        _reminderOffsets.Add(minutesBefore);
        if (atItsOwnTime) _ownTimeReminders.Add(minutesBefore);

        RaiseDomainEvent(new ReminderAdded(
            Guid.NewGuid(), Id.Value, minutesBefore, DateTime.UtcNow));
    }

    public void RemoveReminder(int minutesBefore)
    {
        EnsureNotCancelled("remove reminders from");

        if (!_reminderOffsets.Contains(minutesBefore))
            throw new InvalidOperationException(
                $"No reminder with offset {minutesBefore} minutes exists for this event.");

        _reminderOffsets.Remove(minutesBefore);
        _ownTimeReminders.Remove(minutesBefore);

        RaiseDomainEvent(new ReminderRemoved(
            Guid.NewGuid(), Id.Value, minutesBefore, DateTime.UtcNow));
    }

    public void SetReminderTime(int minutesBefore, bool atItsOwnTime)
    {
        EnsureNotCancelled("change reminders of");

        if (!_reminderOffsets.Contains(minutesBefore))
            throw new InvalidOperationException(
                $"No reminder with offset {minutesBefore} minutes exists for this event.");

        _ownTimeReminders.Remove(minutesBefore);
        if (atItsOwnTime) _ownTimeReminders.Add(minutesBefore);
    }

    private void EnsureNotCancelled(string operation)
    {
        if (Status == EventStatus.Cancelled)
            throw new CalendarEventAlreadyCancelledException(
                $"Cannot {operation} a cancelled event.");
    }

    /// <summary>Forgets an Area that was archived.</summary>
    public void ForgetArea()
    {
        if (AreaId is not { } area) return;
        AreaId = null;
        RaiseDomainEvent(new EventAreaCleared(Guid.NewGuid(), Id.Value, FamilyId.Value, area.Value, DateTime.UtcNow));
    }

#pragma warning disable CS8618
    // EF Core parameterless constructor
    private CalendarEvent() : base(default) { }
#pragma warning restore CS8618
}
