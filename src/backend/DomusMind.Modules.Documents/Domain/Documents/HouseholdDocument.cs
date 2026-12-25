using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;

namespace DomusMind.Domain.Documents;

internal readonly record struct DocumentId(Guid Value) : IAggregateIdentifier;

internal sealed class HouseholdDocument : AggregateRoot<DocumentId>
{
    private readonly List<DocumentRevision> _revisions = [];
    private readonly List<DocumentGrant> _grants = [];

    public FamilyId FamilyId { get; private set; }
    public MemberId OwnerId { get; private set; }
    public string Title { get; private set; } = null!;
    public string Provenance { get; private set; } = null!;
    public string? ExternalUrl { get; private set; }
    public Guid? AssetId { get; private set; }
    public Guid CreationRequestId { get; private set; }
    public Guid? TelegramPairingId { get; private set; }
    public long? TelegramPairingGeneration { get; private set; }
    public Guid? TelegramShareFileRevisionId { get; private set; }
    public bool TelegramGroupSearchAllowed { get; private set; }
    public bool IsFamilyDocument { get; private set; }
    public bool ShareWithWholeFamily { get; private set; }
    public DateTime? DeletedAtUtc { get; private set; }
    public long Version { get; private set; } = 1;
    public DateTime UpdatedAtUtc { get; private set; }
    public IReadOnlyCollection<DocumentGrant> Grants => _grants.AsReadOnly();
    public IReadOnlyCollection<DocumentRevision> Revisions => _revisions.AsReadOnly();

    private HouseholdDocument() : base(default) { }

    public HouseholdDocument(FamilyId familyId, MemberId ownerId, Guid requestId,
        string title, string provenance, Uri? externalUrl, DateTime now, bool familyDocument = false) : base(new(Guid.NewGuid()))
    {
        FamilyId = familyId;
        OwnerId = ownerId;
        CreationRequestId = requestId;
        Title = title;
        Provenance = provenance;
        ExternalUrl = externalUrl?.AbsoluteUri;
        UpdatedAtUtc = now;
        IsFamilyDocument = familyDocument;
        ShareWithWholeFamily = familyDocument;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "Registered", now));
    }

    public void AddPdf(Guid revisionId, Guid requestId, long length, string digest, DateTime now)
    {
        if (ExternalUrl is not null) throw new InvalidOperationException("An external reference has no PDF.");
        _revisions.Add(new DocumentRevision(revisionId, requestId, _revisions.Count + 1, length, digest, now));
        UpdatedAtUtc = now;
        if (_revisions.Count == 1) return;
        Version++;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "Revised", now));
    }

    public void AssociateAsset(Guid? assetId, DateTime now)
    {
        if (AssetId == assetId) return;
        AssetId = assetId;
        Version++;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "AssetAssociationChanged", now));
    }

    public void ShareFromTelegram(Guid pairingId, long pairingGeneration, Guid fileRevisionId,
        IReadOnlySet<MemberId> readers, bool allowSearch, DateTime now)
    {
        if (TelegramPairingId is not null || _revisions.Count != 1 || _revisions[0].Id != fileRevisionId)
            throw new InvalidOperationException("Sharing requires the original attachment as the initial revision.");

        if (IsFamilyDocument)
        {
            Version++;
            UpdatedAtUtc = now;
        }
        else SetReaders(readers, now);
        TelegramPairingId = pairingId;
        TelegramPairingGeneration = pairingGeneration;
        TelegramShareFileRevisionId = fileRevisionId;
        TelegramGroupSearchAllowed = allowSearch;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "SharedFromTelegram", now));
    }

    public void RevokeTelegramGroupSearch(DateTime now)
    {
        if (!TelegramGroupSearchAllowed) return;
        TelegramGroupSearchAllowed = false;
        Version++;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "TelegramGroupSearchRevoked", now));
    }

    public void Delete(DateTime now)
    {
        if (DeletedAtUtc is not null) return;
        DeletedAtUtc = now;
        TelegramGroupSearchAllowed = false;
        Version++;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "Deleted", now));
    }

    public void ShareWithFamily(DateTime now)
    {
        if (!IsFamilyDocument) throw new InvalidOperationException("Legacy private documents require their existing access policy.");
        if (ShareWithWholeFamily) return;
        ShareWithWholeFamily = true;
        _grants.Clear();
        Version++;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "FamilySharingChanged", now));
    }

    public void SetReaders(IReadOnlySet<MemberId> readers, DateTime now)
    {
        if (!IsFamilyDocument && readers.Contains(OwnerId)) throw new InvalidOperationException("The owner already has access.");
        if (!ShareWithWholeFamily && readers.SetEquals(_grants.Select(x => x.MemberId))) return;
        ShareWithWholeFamily = false;
        _grants.RemoveAll(x => !readers.Contains(x.MemberId));
        foreach (var memberId in readers.Except(_grants.Select(x => x.MemberId)))
            _grants.Add(new DocumentGrant(memberId));
        Version++;
        UpdatedAtUtc = now;
        RaiseDomainEvent(new HouseholdDocumentChanged(Id.Value, FamilyId.Value, "ReadersChanged", now));
    }
}

internal sealed class DocumentRevision
{
    private DocumentRevision() { }

    internal DocumentRevision(Guid id, Guid requestId, int number, long length, string digest, DateTime createdAtUtc)
    {
        Id = id;
        RequestId = requestId;
        Number = number;
        Length = length;
        Digest = digest;
        CreatedAtUtc = createdAtUtc;
    }

    public Guid Id { get; private set; }
    public Guid RequestId { get; private set; }
    public int Number { get; private set; }
    public long Length { get; private set; }
    public string Digest { get; private set; } = null!;
    public DateTime CreatedAtUtc { get; private set; }
}

internal sealed class DocumentGrant
{
    private DocumentGrant() { }

    internal DocumentGrant(MemberId memberId) => MemberId = memberId;

    public MemberId MemberId { get; private set; }
}

internal sealed record HouseholdDocumentChanged(Guid DocumentId, Guid FamilyId, string Change, DateTime OccurredAtUtc)
    : IDomainEvent;
