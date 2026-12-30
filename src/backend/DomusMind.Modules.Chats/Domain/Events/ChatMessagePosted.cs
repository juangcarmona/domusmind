using DomusMind.Domain.Abstractions;

namespace DomusMind.Domain.Chats.Events;

internal sealed record ChatMessagePosted(Guid EventId, Guid ChatMessageId, Guid ChatThreadId,
    Guid FamilyId, DateTime OccurredAtUtc) : IDomainEvent;
