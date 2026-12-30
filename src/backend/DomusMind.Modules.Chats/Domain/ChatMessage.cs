using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Chats.Events;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;

namespace DomusMind.Domain.Chats;

/// <summary>A notice that an agent wrote into the Notices thread of one member (TERM-NOTICES-THREAD).</summary>
internal sealed class ChatMessage : AggregateRoot<ChatMessageId>
{
    public Guid ChatThreadId { get; private set; }
    public FamilyId FamilyId { get; private set; }
    public string Text { get; private set; } = string.Empty;
    public string AgentName { get; private set; } = string.Empty;
    public DateTime CreatedAtUtc { get; private set; }

    private ChatMessage(ChatMessageId id, Guid chatThreadId, FamilyId familyId, string agentName, string text,
        DateTime createdAtUtc) : base(id)
    {
        ChatThreadId = chatThreadId;
        FamilyId = familyId;
        AgentName = agentName;
        Text = text;
        CreatedAtUtc = createdAtUtc;
    }

    private ChatMessage() : base(default) { }

    public static ChatMessage PostNotice(ChatMessageId id, Guid threadId, FamilyId familyId,
        string agentName, string text, DateTime createdAtUtc)
    {
        if (threadId == Guid.Empty) throw new ArgumentException("Chat thread id is required.", nameof(threadId));
        if (string.IsNullOrWhiteSpace(agentName) || agentName.Trim().Length > 60)
            throw new ArgumentException("A notice names the agent that wrote it, in at most 60 characters.", nameof(agentName));
        if (string.IsNullOrWhiteSpace(text)) throw new ArgumentException("Message text is required.", nameof(text));
        if (text.Trim().Length > 4000) throw new ArgumentException("Message text cannot exceed 4000 characters.", nameof(text));

        var message = new ChatMessage(id, threadId, familyId, agentName.Trim(), text.Trim(), createdAtUtc);
        message.RaiseDomainEvent(new ChatMessagePosted(Guid.NewGuid(), id.Value, threadId, familyId.Value, createdAtUtc));
        return message;
    }
}
