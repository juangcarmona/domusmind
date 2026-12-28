namespace DomusMind.Modules.Chats.Persistence;

internal sealed class AssistantProviderRouteRecord
{
    public Guid FamilyId { get; set; }
    public string TargetsJson { get; set; } = "[]";
    public DateTime UpdatedAtUtc { get; set; }
}
