using System.Security.Claims;

namespace DomusMind.Modules.Platform.Contracts;

/// <summary>
/// What other modules may know about the work token of the agents host (ADR-0022 decision 3): the authorization policy
/// that accepts only a work token, and the item and lease generation it names. The token alone grants nothing;
/// <see cref="IWorkLeases"/> checks the stored lease.
/// </summary>
public static class AgentWorkAccess
{
    /// <summary>Authorization policy that accepts only a valid work token.</summary>
    public const string Policy = "AgentHostWork";

    public const string ItemClaim = "agent_item";
    public const string GenerationClaim = "agent_generation";

    /// <summary>The item and generation of an authenticated work token principal, or null when the principal carries neither.</summary>
    public static WorkTokenSubject? SubjectOf(ClaimsPrincipal user) =>
        Guid.TryParse(user.FindFirst(ItemClaim)?.Value, out var item) && int.TryParse(user.FindFirst(GenerationClaim)?.Value, out var generation)
            ? new WorkTokenSubject(item, generation)
            : null;
}

/// <summary>The work item and lease generation a work token names.</summary>
public sealed record WorkTokenSubject(Guid ItemId, int Generation);

/// <summary>Reads the stored lease of a work item so a caller can tell a live claim from a stale token.</summary>
public interface IWorkLeases
{
    /// <summary>True when the item is claimed and its stored lease generation equals <paramref name="generation"/>.</summary>
    Task<bool> IsCurrentAsync(Guid itemId, int generation, CancellationToken cancellationToken);
}

/// <summary>
/// Names the household member on whose behalf a live claim works, so a module can search as that member and never as the agent.
/// The answer is the member who made the request, read from the core's own record.
/// </summary>
public interface IWorkRequesters
{
    /// <summary>The requesting member when the item is claimed at <paramref name="generation"/>, or null for a stale claim or an item without a requester.</summary>
    Task<Guid?> RequesterOfAsync(Guid itemId, int generation, CancellationToken cancellationToken);
}
