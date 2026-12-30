using DomusMind.Domain.Operation.Events;
using DomusMind.Domain.Abstractions;
using DomusMind.Modules.Operation.Contracts;

namespace DomusMind.Domain.Operation;

/// <summary>One concrete preparation preview, confirmed once. It cannot authorize applying an artifact.</summary>
internal sealed class RepositoryPreparation : IAggregateRoot
{
    private readonly List<IDomainEvent> _events = [];
    private RepositoryPreparation() { }

    public RepositoryPreparation(Guid id, Guid rootWorkId, Guid ownerAccountId, Guid nodeId, Guid profileRevision,
        string sourceSha256, string specificationDigest, string previewJson, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        if (new[] { id, rootWorkId, ownerAccountId, nodeId, profileRevision }.Any(value => value == Guid.Empty)
            || !Digest(sourceSha256) || !Digest(specificationDigest) || previewJson is not { Length: > 0 and <= 32768 }
            || expiresAt <= createdAt || expiresAt - createdAt > TimeSpan.FromMinutes(10))
            throw new ArgumentException("A bounded concrete preparation is required.");
        (Id, RootWorkId, OwnerAccountId, NodeId, ProfileRevision, SourceSha256, SpecificationDigest, PreviewJson, CreatedAt, ExpiresAt) =
            (id, rootWorkId, ownerAccountId, nodeId, profileRevision, sourceSha256, specificationDigest, previewJson,
                Instant(createdAt), Instant(expiresAt));
        _events.Add(new RepositoryPreparationProposed(Id, OwnerAccountId, NodeId, SpecificationDigest, CreatedAt.UtcDateTime));
    }

    public Guid Id { get; private set; }
    public Guid RootWorkId { get; private set; }
    public Guid OwnerAccountId { get; private set; }
    public Guid NodeId { get; private set; }
    public Guid ProfileRevision { get; private set; }
    public string SourceSha256 { get; private set; } = "";
    public string SpecificationDigest { get; private set; } = "";
    public string PreviewJson { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? WorkNotAfter { get; private set; }
    public Guid? ArtifactExecutionId { get; private set; }
    public string? ArtifactSha256 { get; private set; }
    public string? ArtifactJson { get; private set; }
    public DateTimeOffset? ArtifactCapturedAt { get; private set; }
    public int Revision { get; private set; }
    public Guid AggregateId => Id;
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _events.AsReadOnly();
    public void ClearDomainEvents() => _events.Clear();

    /// <summary>Caller first derives current permission and enrollment; no model or client can attest them.</summary>
    public PreparationConfirmation Confirm(Guid owner, Guid node, Guid profileRevision, string currentSourceSha256,
        string shownSpecificationDigest, DateTimeOffset now)
    {
        if (owner != OwnerAccountId || node != NodeId || profileRevision != ProfileRevision
            || currentSourceSha256 != SourceSha256 || shownSpecificationDigest != SpecificationDigest)
            return PreparationConfirmation.Refused;
        if (ConfirmedAt is not null) return PreparationConfirmation.AlreadyConfirmed;
        var instant = Instant(now);
        if (instant < CreatedAt || instant >= ExpiresAt) return PreparationConfirmation.Refused;
        ConfirmedAt = instant;
        WorkNotAfter = ConfirmedAt.Value.AddSeconds(60);
        Revision++;
        _events.Add(new RepositoryPreparationConfirmed(Id, RootWorkId, OwnerAccountId, NodeId, ProfileRevision,
            SpecificationDigest, WorkNotAfter.Value, ConfirmedAt.Value.UtcDateTime));
        return PreparationConfirmation.Confirmed;
    }

    public bool Capture(Guid executionId, string digest, string artifactJson, DateTimeOffset receivedAt)
    {
        if (ConfirmedAt is null || executionId == Guid.Empty || !Digest(digest) || artifactJson is not { Length: > 0 and <= 8388608 }) return false;
        if (ArtifactJson is not null) return ArtifactExecutionId == executionId && ArtifactSha256 == digest && ArtifactJson == artifactJson;
        ArtifactExecutionId = executionId; ArtifactSha256 = digest; ArtifactJson = artifactJson; ArtifactCapturedAt = Instant(receivedAt); Revision++;
        _events.Add(new RepositoryPreparationCaptured(Id, executionId, digest, ArtifactCapturedAt.Value.UtcDateTime));
        return true;
    }

    // PostgreSQL persists UTC microseconds; the event and the stored confirmation must have exactly the same identity.
    private static DateTimeOffset Instant(DateTimeOffset value) => new(value.UtcTicks - value.UtcTicks % 10, TimeSpan.Zero);

    private static bool Digest(string? value) => value is { Length: 64 }
        && value.All(c => char.IsAsciiDigit(c) || c is >= 'a' and <= 'f');
}

internal enum PreparationConfirmation { Refused, Confirmed, AlreadyConfirmed }
