namespace DomusMind.Modules.Operation.Domain;

/// <summary>One entry of the closed catalogue. A new <see cref="DefinitionHash"/> invalidates every review of it.</summary>
internal sealed class Capability
{
    public string Id { get; set; } = string.Empty;
    public CapabilityKind Kind { get; set; }
    public string DefinitionHash { get; set; } = string.Empty;
    public int Version { get; set; }
}
