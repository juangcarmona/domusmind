namespace DomusMind.Contracts.Chats;

public sealed record ChatMessageModel(Guid ChatMessageId, Guid ChatThreadId, string AuthorName, string Text, DateTime CreatedAtUtc);
