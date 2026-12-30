namespace DomusMind.Modules.Operation.Domain;

/// <summary>
/// One action a member asked for, from the moment it is shown. The record is the history of who asked (UC-CONTROL-HOME-DEVICE)
/// and the single-use claim: <see cref="Claim"/> succeeds once, because the revision is a concurrency token, so one confirmation
/// sends at most one action across processes. A claimed action is never retried; if its outcome is not known it stays unknown.
/// </summary>
internal sealed class HomeActionRecord
{
    public const string Offered = "Offered";
    public const string Claimed = "Claimed";
    public const string Done = "Done";
    public const string Unknown = "Unknown";
    public const string NotSent = "NotSent";
    public const string Cancelled = "Cancelled";

    private HomeActionRecord() { }

    public HomeActionRecord(Guid id, string code, Guid familyId, Guid userId, Guid memberId, string channel, Guid? conversationId,
        Guid connectionId, string entityId, string verb, string description, DateTimeOffset createdAt, DateTimeOffset expiresAt, string? batch = null)
    {
        (Id, Code, FamilyId, UserId, MemberId, Channel, ConversationId, ConnectionId, EntityId, Verb, Description, CreatedAt, ExpiresAt) =
            (id, code, familyId, userId, memberId, channel, conversationId, connectionId, entityId, verb, description, createdAt, expiresAt);
        State = Offered;
        Batch = batch;
    }

    public Guid Id { get; private set; }
    public string Code { get; private set; } = string.Empty;
    public Guid FamilyId { get; private set; }
    public Guid UserId { get; private set; }
    public Guid MemberId { get; private set; }
    public string Channel { get; private set; } = string.Empty;
    public Guid? ConversationId { get; private set; }
    public Guid ConnectionId { get; private set; }
    public string EntityId { get; private set; } = string.Empty;
    public string Verb { get; private set; } = string.Empty;
    public string Description { get; private set; } = string.Empty;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset ExpiresAt { get; private set; }
    public string State { get; private set; } = Offered;
    public DateTimeOffset? ClaimedAt { get; private set; }
    public DateTimeOffset? CompletedAt { get; private set; }
    public string? ReportedValue { get; private set; }
    public DateTimeOffset? ReportedAt { get; private set; }
    public string? Batch { get; private set; }
    public string? BatchOutcome { get; private set; }
    public int Revision { get; private set; }

    public bool IsLive(DateTimeOffset now) => State == Offered && ExpiresAt > now;

    /// <summary>Takes the single use of this offer. Saving it fails for every other claimer of the same revision.</summary>
    public void Claim(DateTimeOffset now)
    {
        if (State != Offered) throw new InvalidOperationException("The offer was already used.");
        State = Claimed;
        ClaimedAt = now;
        Revision++;
    }

    public void Cancel(DateTimeOffset now) { Finish(Cancelled, now); }

    public void Refuse(DateTimeOffset now) { Finish(NotSent, now); }

    public void Complete(string state, DateTimeOffset now, string? reportedValue, DateTimeOffset? reportedAt, string? batchOutcome = null)
    {
        if (state is not (Done or Unknown or NotSent)) throw new ArgumentException("Not an outcome.", nameof(state));
        ReportedValue = reportedValue;
        ReportedAt = reportedAt;
        BatchOutcome = batchOutcome;
        State = state;
        CompletedAt = now;
        Revision++;
    }

    private void Finish(string state, DateTimeOffset now)
    {
        if (State is not (Offered or Claimed)) throw new InvalidOperationException("The offer has an outcome already.");
        State = state;
        CompletedAt = now;
        Revision++;
    }
}
