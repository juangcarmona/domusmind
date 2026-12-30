using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Chats.Events;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;

namespace DomusMind.Domain.Chats;

internal sealed class ChatThread : AggregateRoot<ChatThreadId>
{
    private readonly List<ChatThreadParticipant> _participants = [];

    public FamilyId FamilyId { get; private set; }
    public string Title { get; private set; } = string.Empty;
    public string Kind { get; private set; } = string.Empty;
    public Guid CreatedByMemberId { get; private set; }
    public DateTime CreatedAtUtc { get; private set; }
    public IReadOnlyCollection<ChatThreadParticipant> Participants => _participants.AsReadOnly();

    private ChatThread(ChatThreadId id, FamilyId familyId, string title, string kind,
        Guid createdByMemberId, DateTime createdAtUtc) : base(id)
    {
        FamilyId = familyId;
        Title = title;
        Kind = kind;
        CreatedByMemberId = createdByMemberId;
        CreatedAtUtc = createdAtUtc;
    }

    private ChatThread() : base(default) { }

    /// <summary>
    /// The Notices thread of one member (TERM-NOTICES-THREAD): DomusMind creates it, the member is its only participant, and agents
    /// write results into it.
    /// </summary>
    public static ChatThread CreateNotices(ChatThreadId id, FamilyId familyId, Guid memberId, DateTime createdAtUtc)
    {
        if (memberId == Guid.Empty) throw new ArgumentException("A Notices thread belongs to one member.", nameof(memberId));
        var thread = new ChatThread(id, familyId, "Notices", NoticesKind, memberId, createdAtUtc);
        thread._participants.Add(ChatThreadParticipant.Create(memberId));
        thread.RaiseDomainEvent(new ChatThreadCreated(Guid.NewGuid(), id.Value, familyId.Value, memberId, createdAtUtc));
        return thread;
    }

    public const string NoticesKind = "Notices";
}
