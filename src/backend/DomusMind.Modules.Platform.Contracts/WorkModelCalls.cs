namespace DomusMind.Modules.Platform.Contracts;

/// <summary>Routing values of a request (ADR-0028 decision 3). Nothing leaves the household unless the request is <see cref="HostedAllowed"/>.</summary>
public static class WorkRoutings
{
    public const string LocalOnly = "local_only";
    public const string HostedAllowed = "hosted_allowed";
}

/// <summary>
/// What the model endpoint and Knowledge need from the work tree of a live claim (ADR-0022 decision 5, ADR-0028 decisions 3
/// and 4): the routing that applies, the charge of a model call to the one budget of the root, and the document mark.
/// Every method answers for a live claim only; a stale, expired, cancelled or unknown claim gets nothing.
/// </summary>
public interface IWorkModelCalls
{
    /// <summary>
    /// The routing that applies to the claim, or null when the claim is not live. It is the root's routing, tightened by the
    /// document mark of the root and by the part's own routing: a part can only tighten.
    /// </summary>
    Task<string?> RoutingOfAsync(Guid itemId, int generation, CancellationToken cancellationToken);

    /// <summary>Charges one model call to the root budget in one conditional statement. False when the claim is not live or the calls or tokens of the request are spent.</summary>
    Task<bool> TryChargeCallAsync(Guid itemId, int generation, CancellationToken cancellationToken);

    /// <summary>Adds the tokens a call used to the root budget, never past its limit. Recorded even when the claim ended during the call, because the tokens were spent.</summary>
    Task RecordTokensAsync(Guid itemId, int tokens, CancellationToken cancellationToken);

    /// <summary>Marks the root and the part document derived, so every later call of the request is local only. False when the claim is not live.</summary>
    Task<bool> MarkDocumentDerivedAsync(Guid itemId, int generation, CancellationToken cancellationToken,
        IReadOnlyCollection<AgentDocumentVersion>? evidence = null);
}


public sealed record AgentDocumentVersion(string SourceId, string Version);

/// <summary>Checks exact document versions against the current permissions of an account.</summary>
public interface IAgentDocumentAccess
{
    Task<bool> IsCurrentAsync(Guid account, IReadOnlyCollection<AgentDocumentVersion> evidence, CancellationToken ct);
}
