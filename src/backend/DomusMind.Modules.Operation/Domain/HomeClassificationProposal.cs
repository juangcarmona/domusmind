namespace DomusMind.Modules.Operation.Domain;

internal sealed class HomeClassificationProposal
{
    private HomeClassificationProposal() { }

    public HomeClassificationProposal(Guid id, Guid familyId, Guid userId, string snapshot, DateTimeOffset expiresAt)
    {
        (Id, FamilyId, UserId, Snapshot, ExpiresAt) = (id, familyId, userId, snapshot, expiresAt);
    }

    public Guid Id { get; private set; }
    public Guid FamilyId { get; private set; }
    public Guid UserId { get; private set; }
    public string Snapshot { get; private set; } = "";
    public DateTimeOffset ExpiresAt { get; private set; }
    public DateTimeOffset? AppliedAt { get; private set; }

    internal void Apply(DateTimeOffset now) => AppliedAt = now;
}
