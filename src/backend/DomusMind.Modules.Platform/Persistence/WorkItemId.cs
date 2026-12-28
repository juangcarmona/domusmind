namespace DomusMind.Modules.Platform.Persistence;

/// <summary>Identifier of a queued work item (ADR-0010: GUID-backed, strongly typed).</summary>
internal readonly record struct WorkItemId(Guid Value)
{
    public static WorkItemId New() => new(Guid.NewGuid());

    public override string ToString() => Value.ToString();
}
