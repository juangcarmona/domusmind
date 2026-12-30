namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Reads the display name for an existing household agent. Agent identity and grants are unchanged.</summary>
public interface IFamilyAgentNames
{
    Task<string?> FindAsync(Guid household, string agent, CancellationToken cancellationToken);
}
