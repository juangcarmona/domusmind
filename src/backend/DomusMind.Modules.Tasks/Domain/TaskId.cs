using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Tasks;

internal readonly record struct TaskId(Guid Value) : IAggregateIdentifier, IComparable<TaskId>
{
    public static TaskId New() => new(Guid.NewGuid());
    public static TaskId From(Guid value) => new(value);

    public int CompareTo(TaskId other) => Value.CompareTo(other.Value);

    public override string ToString() => Value.ToString();
}
