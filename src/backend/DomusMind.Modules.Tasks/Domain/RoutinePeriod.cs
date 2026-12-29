using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;

namespace DomusMind.Domain.Tasks;

/// <summary>How a routine was from one day until another, which is not included. A pause leaves days without a period.</summary>
internal sealed record RoutinePeriod(
    DateOnly From,
    DateOnly Until,
    RoutineName Name,
    RoutineScope Scope,
    HexColor Color,
    RoutineSchedule Schedule,
    IReadOnlyCollection<MemberId> TargetMemberIds)
{
    public bool OccursOn(DateOnly date) => From <= date && date < Until && Schedule.OccursOn(date);
}
