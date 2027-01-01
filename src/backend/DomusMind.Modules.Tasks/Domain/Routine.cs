using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.Events;
using DomusMind.Domain.Tasks.ValueObjects;

namespace DomusMind.Domain.Tasks;

internal sealed class Routine : AggregateRoot<RoutineId>
{
    private readonly List<RoutineTargetMember> _targetMembers = [];

    public Guid? CreatedByMemberId { get; private set; }
    public FamilyId FamilyId { get; private set; }
    public RoutineName Name { get; private set; }
    public RoutineScope Scope { get; private set; }
    public HexColor Color { get; private set; }
    public RoutineSchedule Schedule { get; private set; }
    public RoutineStatus Status { get; private set; }
    public ResponsibilityDomainId? AreaId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    /// <summary>The first day on which the current definition counts, while the routine is active.</summary>
    public DateOnly ShownFrom { get; private set; }

    /// <summary>The day on which a paused routine is active again by itself, or null when a person has to resume it.</summary>
    public DateOnly? PausedUntil { get; private set; }

    /// <summary>How the routine was before. A change or a pause does not alter the days that have passed.</summary>
    public IReadOnlyList<RoutinePeriod> PastPeriods { get; private set; } = [];

    internal IReadOnlyList<RoutineException> Exceptions { get; private set; } = [];

    public IReadOnlyCollection<MemberId> TargetMemberIds =>
        _targetMembers.Select(x => x.MemberId).ToArray();

    private Routine(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        HexColor color,
        RoutineSchedule schedule,
        ResponsibilityDomainId? areaId,
        IEnumerable<MemberId> targetMembers,
        DateTime createdAtUtc,
        DateOnly shownFrom)
        : base(id)
    {
        FamilyId = familyId;
        Name = name;
        Scope = scope;
        Color = color;
        Schedule = schedule;
        AreaId = areaId;
        Status = RoutineStatus.Active;
        CreatedAtUtc = createdAtUtc;
        ShownFrom = shownFrom;

        ReplaceTargetMembers(targetMembers);
    }

    public static Routine Create(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        HexColor color,
        RoutineSchedule schedule,
        ResponsibilityDomainId? areaId,
        IEnumerable<MemberId>? targetMembers,
        DateTime? createdAtUtc = null,
        DateOnly? today = null, Guid? createdByMemberId = null)
    {
        var effectiveCreatedAtUtc = createdAtUtc ?? DateTime.UtcNow;
        var members = targetMembers?.Distinct().ToList() ?? [];

        ValidateScope(scope, members);

        var routine = new Routine(
            id,
            familyId,
            name,
            scope,
            color,
            schedule,
            areaId,
            members,
            effectiveCreatedAtUtc,
            today ?? DateOnly.FromDateTime(effectiveCreatedAtUtc));

        routine.CreatedByMemberId = createdByMemberId;
        routine.RaiseDomainEvent(new RoutineCreated(
            Guid.NewGuid(),
            id.Value,
            familyId.Value,
            name.Value,
            scope.ToString(),
            color.Value,
            effectiveCreatedAtUtc));

        return routine;
    }

    public static Routine Create(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        HexColor color,
        RoutineSchedule schedule,
        IEnumerable<MemberId>? targetMembers,
        DateTime? createdAtUtc = null)
        => Create(id, familyId, name, scope, color, schedule, null, targetMembers, createdAtUtc);

    public void Update(
        RoutineName newName,
        RoutineScope newScope,
        HexColor newColor,
        RoutineSchedule newSchedule,
        ResponsibilityDomainId? newAreaId,
        IEnumerable<MemberId>? targetMembers = null,
        DateOnly? today = null)
    {
        var members = targetMembers?.Distinct().ToList() ?? [];

        ValidateScope(newScope, members);
        EndDuePause(today);
        if (Status == RoutineStatus.Active) ClosePeriod(today);

        Name = newName;
        Scope = newScope;
        Color = newColor;
        Schedule = newSchedule;
        AreaId = newAreaId;

        ReplaceTargetMembers(members);

        RaiseDomainEvent(new RoutineUpdated(
            Guid.NewGuid(),
            Id.Value,
            newName.Value,
            newScope.ToString(),
            newColor.Value,
            DateTime.UtcNow));
    }

    public void Update(
        RoutineName newName,
        RoutineScope newScope,
        HexColor newColor,
        RoutineSchedule newSchedule,
        IEnumerable<MemberId>? targetMembers)
        => Update(newName, newScope, newColor, newSchedule, null, targetMembers);

    public void Pause(DateOnly? today = null, DateOnly? until = null)
    {
        EndDuePause(today);
        if (Status == RoutineStatus.Paused)
            throw new InvalidOperationException("Routine is already paused.");

        ClosePeriod(today);
        Status = RoutineStatus.Paused;
        PausedUntil = until;

        RaiseDomainEvent(new RoutinePaused(
            Guid.NewGuid(),
            Id.Value,
            DateTime.UtcNow));
    }

    public void Resume(DateOnly? today = null)
    {
        EndDuePause(today);
        if (Status == RoutineStatus.Active)
            throw new InvalidOperationException("Routine is already active.");

        ShownFrom = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        PausedUntil = null;
        Status = RoutineStatus.Active;

        RaiseDomainEvent(new RoutineResumed(
            Guid.NewGuid(),
            Id.Value,
            DateTime.UtcNow));
    }

    public void Delete()
    {
        RaiseDomainEvent(new RoutineDeleted(Guid.NewGuid(), Id.Value, FamilyId.Value, DateTime.UtcNow));
    }

    public void ClearArea()
    {
        if (AreaId is null) return;
        var previousAreaId = AreaId.Value;
        AreaId = null;
        RaiseDomainEvent(new RoutineAreaCleared(
            Guid.NewGuid(), Id.Value, FamilyId.Value, previousAreaId.Value, DateTime.UtcNow));
    }

    internal void SetSkipped(DateOnly date, DateOnly today, bool skipped)
    {
        if (date < today) throw new InvalidOperationException("Past occurrences cannot change.");
        var existing = Exceptions.SingleOrDefault(item => item.OriginalDate == date);
        if (skipped)
        {
            if (existing is not null) return;
            if (OccurrenceOn(date) is null) throw new InvalidOperationException("No occurrence on this date.");
            Exceptions = [.. Exceptions, new RoutineException(date)];
        }
        else
        {
            if (existing is null) return;
            Exceptions = [.. Exceptions.Where(item => item != existing)];
        }
        RaiseDomainEvent(new RoutineSkipChanged(Guid.NewGuid(), Id.Value, date, skipped, DateTime.UtcNow));
    }

    /// <summary>How the routine is on a day on which it occurs, or null when it does not occur.</summary>
    public RoutinePeriod? OccurrenceOn(DateOnly date)
    {
        if (Exceptions.Any(item => item.OriginalDate == date)) return null;
        var periods = PastPeriods.Concat(ActiveFrom is { } from ? [CurrentPeriod(from, DateOnly.MaxValue)] : []);
        return periods.FirstOrDefault(period => period.OccursOn(date));
    }

    internal void ValidateQuietHoursException(DateOnly today)
    {
        if (Schedule.Reminder is not { AtItsOwnTime: true } reminder) return;
        if (reminder.OwnTimeDate is not { } date || date < today || OccurrenceOn(date) is null)
            throw new InvalidOperationException("Choose one scheduled day for the quiet hours exception.");
    }

    public RoutineStatus StatusOn(DateOnly today) => ActiveFrom <= today ? RoutineStatus.Active : RoutineStatus.Paused;

    private DateOnly? ActiveFrom => Status == RoutineStatus.Active ? ShownFrom : PausedUntil;

    private RoutinePeriod CurrentPeriod(DateOnly from, DateOnly until) => new(from, until, Name, Scope, Color, Schedule, TargetMemberIds);

    /// <summary>Ends a pause whose date has come. Nobody has to act, so it happens when the routine is next used.</summary>
    private void EndDuePause(DateOnly? today)
    {
        if (Status != RoutineStatus.Paused || PausedUntil is not { } until || until > (today ?? DateOnly.FromDateTime(DateTime.UtcNow))) return;
        (Status, ShownFrom, PausedUntil) = (RoutineStatus.Active, until, null);
    }

    private void ClosePeriod(DateOnly? today)
    {
        var day = today ?? DateOnly.FromDateTime(DateTime.UtcNow);
        if (ShownFrom < day) PastPeriods = [.. PastPeriods, CurrentPeriod(ShownFrom, day)];
        ShownFrom = day;
    }

    private void ReplaceTargetMembers(IEnumerable<MemberId> members)
    {
        _targetMembers.Clear();
        _targetMembers.AddRange(members.Select(RoutineTargetMember.Create));
    }

    private static void ValidateScope(RoutineScope scope, IReadOnlyCollection<MemberId> members)
    {
        if (scope == RoutineScope.Members && members.Count == 0)
            throw new InvalidOperationException("Member-scoped routine must target at least one member.");
    }

#pragma warning disable CS8618
    private Routine() : base(default) { }
#pragma warning restore CS8618
}
