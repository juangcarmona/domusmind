namespace DomusMind.Modules.Platform.Contracts;

/// <summary>
/// The grant of one admitted request (ADR-0022 decision 3, BR-AGENT-WORK-IS-GRANTED): the member who made the request
/// and the tools the request allows. It is read from the core's own record of the request, never from a caller.
/// </summary>
public sealed record RequestGrant(
    Guid RootId, Guid MemberId, IReadOnlySet<string> Tools, HouseholdMemoryGrant? Memory = null);

[Flags]
public enum AgentMemoryAccess
{
    None = 0,
    Read = 1,
    Write = 2,
    ReadHandoff = 4,
    WriteHandoff = 8,
}

/// <summary>Memory routes are authorized separately from the tools advertised to the model.</summary>
public sealed record HouseholdMemoryGrant(Guid HouseholdId, AgentMemoryAccess Access);

/// <summary>
/// What the core derives about the agent behind a live claim on every call: the item and lease generation the work token
/// names, the agent from the stored item, the household member who made the request, the grant, and the tools the agent
/// may use. Nothing in it comes from the request the agents host sends. <paramref name="Kind"/> is the kind of the stored item:
/// a household request, or skill work (a proposal or a decision), which has no member, no grant and no tools.
/// </summary>
public sealed record AgentPrincipal(
    Guid ItemId,
    int Generation,
    Guid RootId,
    string Agent,
    Guid MemberId,
    RequestGrant Grant,
    IReadOnlySet<string> Tools,
    string Kind = "agent-request",
    Guid? OperatorNodeId = null,
    DateTimeOffset? WorkDeadline = null,
    string? OperatorQuestion = null,
    Guid? RepositoryPreparationId = null,
    Guid? RepositoryApplicationId = null)
{
    /// <summary>True when the agent may use <paramref name="tool"/>. An unknown tool name and a tool outside the allowlist answer the same.</summary>
    public bool MayUse(string tool) => Tools.Contains(tool);
}

/// <summary>Why no principal could be derived. Maps to 401, 403, 404 and 409.</summary>
public enum AgentRefusal
{
    Unauthorized,
    Forbidden,
    NotFound,
    Conflict,
}

/// <summary>Either a principal or the refusal that stopped the derivation.</summary>
public sealed record AgentDerivation(AgentPrincipal? Principal, AgentRefusal? Refusal)
{
    public static AgentDerivation Allowed(AgentPrincipal principal) => new(principal, null);

    public static AgentDerivation Refused(AgentRefusal refusal) => new(null, refusal);
}

/// <summary>
/// Derives the principal of a work token on every call (ADR-0022 decision 3). The stored item decides: a lease that expired,
/// a generation that changed, an agent outside the catalogue or an item without a requester are refused.
/// </summary>
public interface IAgentAuthority
{
    Task<AgentDerivation> DeriveAsync(WorkTokenSubject? subject, CancellationToken cancellationToken);
}

/// <summary>The single seam for what a request allows. Today the grant is the requester's admitted request; named grants come later.</summary>
public interface IAgentGrants
{
    /// <summary>The grant of <paramref name="rootId"/> for <paramref name="member"/>, or null when that member did not make the request.</summary>
    Task<RequestGrant?> GrantForAsync(Guid rootId, Guid member, CancellationToken cancellationToken);
}
