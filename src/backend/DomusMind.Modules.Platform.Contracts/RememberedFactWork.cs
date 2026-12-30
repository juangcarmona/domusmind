namespace DomusMind.Modules.Platform.Contracts;

/// <summary>A live audience derived by the core. A null private account permits family facts only.</summary>
public sealed record RememberedFactAudience(Guid FamilyId, Guid? PrivateAccountId);
public sealed record RememberedFactVersion(Guid Id, DateTimeOffset ConfirmedAt);

public interface IRememberedFactWork
{
    Task<RememberedFactAudience?> AudienceAsync(AgentPrincipal agent, CancellationToken ct);
    Task<bool> TrySpendAsync(AgentPrincipal agent, CancellationToken ct) => Task.FromResult(true);
    Task<bool> TrackAsync(AgentPrincipal agent, IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct);
}

public interface IRememberedFactEvidence
{
    Task<bool> HasFamilyFactsAsync(Guid family, CancellationToken ct);
    Task<IReadOnlyList<string>?> ReadCurrentAsync(RememberedFactAudience audience, IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct);
    Task<bool> IsCurrentAsync(RememberedFactAudience audience, IReadOnlyList<RememberedFactVersion> evidence, CancellationToken ct);
}
