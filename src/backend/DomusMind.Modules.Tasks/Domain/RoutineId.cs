using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Tasks;

internal readonly record struct RoutineId(Guid Value) : IAggregateIdentifier, IComparable<RoutineId>
{
    public static RoutineId New() => new(Guid.NewGuid());
    public static RoutineId From(Guid value) => new(value);

    public int CompareTo(RoutineId other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString();
}
