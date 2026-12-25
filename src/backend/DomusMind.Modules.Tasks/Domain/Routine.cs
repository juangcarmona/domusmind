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

    public FamilyId FamilyId { get; private set; }
    public RoutineName Name { get; private set; }
    public RoutineScope Scope { get; private set; }
    public RoutineKind Kind { get; private set; }
    public HexColor Color { get; private set; }
    public RoutineSchedule Schedule { get; private set; }
    public RoutineStatus Status { get; private set; }
    public ResponsibilityDomainId? AreaId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }

    public IReadOnlyCollection<MemberId> TargetMemberIds =>
        _targetMembers.Select(x => x.MemberId).ToArray();

    private Routine(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        RoutineKind kind,
        HexColor color,
        RoutineSchedule schedule,
        ResponsibilityDomainId? areaId,
        IEnumerable<MemberId> targetMembers,
        DateTime createdAtUtc)
        : base(id)
    {
        FamilyId = familyId;
        Name = name;
        Scope = scope;
        Kind = kind;
        Color = color;
        Schedule = schedule;
        AreaId = areaId;
        Status = RoutineStatus.Active;
        CreatedAtUtc = createdAtUtc;

        ReplaceTargetMembers(targetMembers);
    }

    public static Routine Create(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        RoutineKind kind,
        HexColor color,
        RoutineSchedule schedule,
        ResponsibilityDomainId? areaId,
        IEnumerable<MemberId>? targetMembers,
        DateTime? createdAtUtc = null)
    {
        var effectiveCreatedAtUtc = createdAtUtc ?? DateTime.UtcNow;
        var members = targetMembers?.Distinct().ToList() ?? [];

        ValidateScope(scope, members);

        var routine = new Routine(
            id,
            familyId,
            name,
            scope,
            kind,
            color,
            schedule,
            areaId,
            members,
            effectiveCreatedAtUtc);

        routine.RaiseDomainEvent(new RoutineCreated(
            Guid.NewGuid(),
            id.Value,
            familyId.Value,
            name.Value,
            scope.ToString(),
            kind.ToString(),
            color.Value,
            effectiveCreatedAtUtc));

        return routine;
    }

    public static Routine Create(
        RoutineId id,
        FamilyId familyId,
        RoutineName name,
        RoutineScope scope,
        RoutineKind kind,
        HexColor color,
        RoutineSchedule schedule,
        IEnumerable<MemberId>? targetMembers,
        DateTime? createdAtUtc = null)
        => Create(id, familyId, name, scope, kind, color, schedule, null, targetMembers, createdAtUtc);

    public void Update(
        RoutineName newName,
        RoutineScope newScope,
        RoutineKind newKind,
        HexColor newColor,
        RoutineSchedule newSchedule,
        ResponsibilityDomainId? newAreaId,
        IEnumerable<MemberId>? targetMembers = null)
    {
        var members = targetMembers?.Distinct().ToList() ?? [];

        ValidateScope(newScope, members);

        Name = newName;
        Scope = newScope;
        Kind = newKind;
        Color = newColor;
        Schedule = newSchedule;
        AreaId = newAreaId;

        ReplaceTargetMembers(members);

        RaiseDomainEvent(new RoutineUpdated(
            Guid.NewGuid(),
            Id.Value,
            newName.Value,
            newScope.ToString(),
            newKind.ToString(),
            newColor.Value,
            DateTime.UtcNow));
    }

    public void Update(
        RoutineName newName,
        RoutineScope newScope,
        RoutineKind newKind,
        HexColor newColor,
        RoutineSchedule newSchedule,
        IEnumerable<MemberId>? targetMembers)
        => Update(newName, newScope, newKind, newColor, newSchedule, null, targetMembers);

    public void Pause()
    {
        if (Status == RoutineStatus.Paused)
            throw new InvalidOperationException("Routine is already paused.");

        Status = RoutineStatus.Paused;

        RaiseDomainEvent(new RoutinePaused(
            Guid.NewGuid(),
            Id.Value,
            DateTime.UtcNow));
    }

    public void Resume()
    {
        if (Status == RoutineStatus.Active)
            throw new InvalidOperationException("Routine is already active.");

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

    public bool AppliesTo(MemberId memberId)
        => Scope == RoutineScope.Household || _targetMembers.Any(x => x.MemberId == memberId);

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
