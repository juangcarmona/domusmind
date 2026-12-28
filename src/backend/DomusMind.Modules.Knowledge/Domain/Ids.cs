namespace DomusMind.Modules.Knowledge.Domain;

internal readonly record struct KnowledgeSourceId(Guid Value)
{
    public static KnowledgeSourceId New() => new(Guid.NewGuid());
}

internal readonly record struct PassageId(Guid Value)
{
    public static PassageId New() => new(Guid.NewGuid());
}

internal readonly record struct MemoryEntryId(Guid Value)
{
    public static MemoryEntryId New() => new(Guid.NewGuid());
}

internal readonly record struct HandoffId(Guid Value)
{
    public static HandoffId New() => new(Guid.NewGuid());
}
