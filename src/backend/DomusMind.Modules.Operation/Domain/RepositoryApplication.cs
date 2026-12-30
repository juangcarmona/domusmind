using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Operation.Events;

namespace DomusMind.Domain.Operation;

/// <summary>One exact artifact application, separately confirmed. It owns evidence and never retries a file effect.</summary>
internal sealed class RepositoryApplication : IAggregateRoot
{
    private readonly List<IDomainEvent> _events = [];
    private RepositoryApplication() { }
    internal RepositoryApplication(Guid id, Guid rootWorkId, Guid ownerAccountId, Guid nodeId, Guid profileRevision,
        Guid preparationId, string artifactSha256, string specificationDigest, string previewJson, DateTimeOffset createdAt, DateTimeOffset expiresAt)
    {
        if (new[] { id, rootWorkId, ownerAccountId, nodeId, profileRevision, preparationId }.Any(g => g == Guid.Empty)
            || !Digest(artifactSha256) || !Digest(specificationDigest) || previewJson is not { Length: > 0 and <= 65536 }
            || expiresAt <= createdAt || expiresAt - createdAt > TimeSpan.FromMinutes(10))
            throw new ArgumentException("A bounded concrete application is required.");
        (Id, RootWorkId, OwnerAccountId, NodeId, ProfileRevision, PreparationId, ArtifactSha256, SpecificationDigest, PreviewJson, CreatedAt, ExpiresAt) =
            (id, rootWorkId, ownerAccountId, nodeId, profileRevision, preparationId, artifactSha256, specificationDigest, previewJson, Instant(createdAt), Instant(expiresAt));
        _events.Add(new RepositoryApplicationProposed(Id, OwnerAccountId, NodeId, SpecificationDigest, CreatedAt.UtcDateTime));
    }
    public Guid Id { get; private set; }
    public Guid RootWorkId { get; private set; }
    public Guid OwnerAccountId { get; private set; }
    public Guid NodeId { get; private set; }
    public Guid ProfileRevision { get; private set; }
    public Guid PreparationId { get; private set; }
    public string ArtifactSha256 { get; private set; } = "";
    public string SpecificationDigest { get; private set; } = "";
    public string PreviewJson { get; private set; } = "";
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? ConfirmedAt { get; private set; }
    public DateTimeOffset? WorkNotAfter { get; private set; }
    public Guid? ReceiptExecutionId { get; private set; }
    public string? ReceiptSha256 { get; private set; }
    public string? ReceiptJson { get; private set; }
    public int Revision { get; private set; }
    public Guid AggregateId => Id;
    public IReadOnlyCollection<IDomainEvent> DomainEvents => _events.AsReadOnly();
    public void ClearDomainEvents() => _events.Clear();

    internal ApplicationConfirmation Confirm(Guid owner, Guid node, Guid revision, string shownDigest, DateTimeOffset now)
    {
        if (owner != OwnerAccountId || node != NodeId || revision != ProfileRevision || shownDigest != SpecificationDigest)
            return ApplicationConfirmation.Refused;
        if (ConfirmedAt is not null) return ApplicationConfirmation.AlreadyConfirmed;
        var instant = Instant(now);
        if (instant < CreatedAt || instant >= ExpiresAt) return ApplicationConfirmation.Refused;
        ConfirmedAt = instant; WorkNotAfter = instant.AddSeconds(60); Revision++;
        _events.Add(new RepositoryApplicationConfirmed(Id, RootWorkId, OwnerAccountId, NodeId, ProfileRevision,
            SpecificationDigest, WorkNotAfter.Value, instant.UtcDateTime));
        return ApplicationConfirmation.Confirmed;
    }

    internal bool Observe(Guid executionId, string digest, string receiptJson, DateTimeOffset receivedAt)
    {
        if (ConfirmedAt is null || executionId == Guid.Empty || !Digest(digest) || receiptJson is not { Length: > 0 and <= 16384 }) return false;
        if (ReceiptJson is not null) return ReceiptExecutionId == executionId && ReceiptSha256 == digest && ReceiptJson == receiptJson;
        ReceiptExecutionId = executionId; ReceiptSha256 = digest; ReceiptJson = receiptJson; Revision++;
        _events.Add(new RepositoryApplicationObserved(Id, executionId, digest, Instant(receivedAt).UtcDateTime));
        return true;
    }
    private static DateTimeOffset Instant(DateTimeOffset v) => new(v.UtcTicks - v.UtcTicks % 10, TimeSpan.Zero);
    private static bool Digest(string? value) => value is { Length: 64 } && value.All(c => char.IsAsciiDigit(c) || c is >= 'a' and <= 'f');
}
internal enum ApplicationConfirmation { Refused, Confirmed, AlreadyConfirmed }
