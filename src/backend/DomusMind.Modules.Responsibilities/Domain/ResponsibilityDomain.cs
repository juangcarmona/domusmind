using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Responsibilities.ValueObjects;


namespace DomusMind.Domain.Responsibilities;

internal sealed class ResponsibilityDomain : AggregateRoot<ResponsibilityDomainId>
{
    private readonly List<MemberId> _secondaryOwnerIds = [];

    public Guid? CreatedByMemberId { get; private set; }
    public FamilyId FamilyId { get; private set; }
    public ResponsibilityAreaName Name { get; private set; }
    public HexColor Color { get; private set; }
    public MemberId? PrimaryOwnerId { get; private set; }
    public IReadOnlyCollection<MemberId> SecondaryOwnerIds => _secondaryOwnerIds.AsReadOnly();
    public DateTime CreatedAtUtc { get; private set; }
    public bool IsArchived { get; private set; }

    private ResponsibilityDomain(
        ResponsibilityDomainId id,
        FamilyId familyId,
        ResponsibilityAreaName name,
        HexColor color,
        DateTime createdAtUtc)
        : base(id)
    {
        FamilyId = familyId;
        Name = name;
        Color = color;
        CreatedAtUtc = createdAtUtc;
    }

    public static ResponsibilityDomain Create(
        ResponsibilityDomainId id,
        FamilyId familyId,
        ResponsibilityAreaName name,
        HexColor color,
        DateTime createdAtUtc, Guid? createdByMemberId = null)
    {
        var domain = new ResponsibilityDomain(id, familyId, name, color, createdAtUtc);
        domain.CreatedByMemberId = createdByMemberId;
        domain.RaiseDomainEvent(new ResponsibilityDomainCreated(
            Guid.NewGuid(), id.Value, familyId.Value, createdAtUtc));
        return domain;
    }

    /// <summary>Gives the Area its Owner. When it already has another one, this is a transfer, so that it can be traced.</summary>
    public void AssignPrimaryOwner(MemberId memberId)
    {
        EnsureActive();

        if (PrimaryOwnerId == memberId) return;
        if (PrimaryOwnerId is not null)
        {
            TransferPrimaryOwner(memberId);
            return;
        }

        _secondaryOwnerIds.Remove(memberId);
        PrimaryOwnerId = memberId;
        RaiseDomainEvent(new PrimaryOwnerAssigned(
            Guid.NewGuid(), Id.Value, memberId.Value, DateTime.UtcNow));
    }

    public void AssignSecondaryOwner(MemberId memberId)
    {
        EnsureActive();

        if (PrimaryOwnerId == memberId)
            throw new InvalidOperationException("The Owner of an Area is not also its Support.");

        if (_secondaryOwnerIds.Contains(memberId))
            throw new InvalidOperationException(
                $"Member '{memberId.Value}' is already a secondary owner of this responsibility domain.");

        _secondaryOwnerIds.Add(memberId);
        RaiseDomainEvent(new SecondaryOwnerAssigned(
            Guid.NewGuid(), Id.Value, memberId.Value, DateTime.UtcNow));
    }

    public void RemoveSecondaryOwner(MemberId memberId)
    {
        EnsureActive();

        _secondaryOwnerIds.Remove(memberId);
    }

    public void TransferPrimaryOwner(MemberId newOwnerId)
    {
        EnsureActive();

        if (PrimaryOwnerId == newOwnerId) return;

        _secondaryOwnerIds.Remove(newOwnerId);
        var previousOwnerId = PrimaryOwnerId;
        PrimaryOwnerId = newOwnerId;
        RaiseDomainEvent(new ResponsibilityTransferred(
            Guid.NewGuid(), Id.Value, previousOwnerId?.Value, newOwnerId.Value, DateTime.UtcNow));
    }

    public void Rename(ResponsibilityAreaName newName)
    {
        EnsureActive();

        Name = newName;
    }

    public void Repaint(HexColor newColor)
    {
        EnsureActive();

        Color = newColor;
    }

    public void Archive()
    {
        if (IsArchived)
            throw new InvalidOperationException("Responsibility area is already archived.");

        IsArchived = true;
        RaiseDomainEvent(new ResponsibilityDomainArchived(
            Guid.NewGuid(), Id.Value, FamilyId.Value, DateTime.UtcNow));
    }

    public void Restore()
    {
        if (!IsArchived)
            throw new InvalidOperationException("Responsibility area is not archived.");

        IsArchived = false;
        RaiseDomainEvent(new ResponsibilityDomainRestored(
            Guid.NewGuid(), Id.Value, FamilyId.Value, DateTime.UtcNow));
    }

    /// <summary>An archived Area stays as it was until it is restored.</summary>
    private void EnsureActive()
    {
        if (IsArchived)
            throw new InvalidOperationException("An archived Area cannot change.");
    }

#pragma warning disable CS8618
    // EF Core parameterless constructor
    private ResponsibilityDomain() : base(default) { }
#pragma warning restore CS8618
}
