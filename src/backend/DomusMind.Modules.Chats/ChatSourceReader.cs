using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Chats;

/// <summary>Chat data for Inbox: whether a thread is the household thread and the text of a source message.</summary>
internal sealed class ChatSourceReader(ChatsDbContext db) : IChatSourceReader
{
    public async Task<bool> IsHouseholdThreadAsync(Guid threadId, CancellationToken cancellationToken)
    {
        var thread = await db.Threads.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ChatThreadId.From(threadId), cancellationToken);
        return thread?.Kind == "Household";
    }

    public async Task<string?> GetMessageTextAsync(Guid messageId, CancellationToken cancellationToken) =>
        (await db.Messages.AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ChatMessageId.From(messageId), cancellationToken))?.Text;
}
