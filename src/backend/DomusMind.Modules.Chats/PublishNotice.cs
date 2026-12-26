using System.Security.Cryptography;
using System.Text;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Chats.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Chats;

/// <summary>
/// Writes a published agent result into the recipient's Notices thread (TERM-NOTICES-THREAD, BR-TRIGGER-IS-NOT-PUBLICATION). The
/// thread and the message take identifiers derived from the household, member and delivery key, so the primary key is the
/// once-only rule: a repeated key, or two requests at once, can store neither a second thread nor a second message. Only the
/// recipient is a participant, so no other member lists or reads it (BR-CHAT-MEMBER-ACCESS).
/// </summary>
internal sealed class ChatPublications(ChatsDbContext db, IEventLogWriter events, IHouseholdReader household) : IChatPublications
{
    public async Task<NoticeOutcome> PublishNoticeAsync(AgentNotice notice, CancellationToken cancellationToken)
    {
        var roster = await household.GetMembersAsync(notice.HouseholdId, cancellationToken);
        var recipient = roster?.FirstOrDefault(x => x.AuthUserId == notice.RecipientUserId);
        if (recipient is null) return NoticeOutcome.RecipientNotFound;

        var familyId = FamilyId.From(notice.HouseholdId);
        var messageId = ChatMessageId.From(Derive("message", notice.HouseholdId, notice.DeliveryKey));
        if (await db.Messages.AnyAsync(x => x.Id == messageId, cancellationToken)) return NoticeOutcome.Delivered;

        var threadId = ChatThreadId.From(Derive("thread", notice.HouseholdId, recipient.Id.ToString("N")));
        var now = DateTime.UtcNow;
        ChatMessage message;
        try
        {
            message = ChatMessage.PostNotice(messageId, threadId.Value, familyId, notice.AgentName, notice.Text ?? string.Empty, now);
        }
        catch (ArgumentException)
        {
            return NoticeOutcome.InvalidText;
        }

        try
        {
            if (!await db.Threads.AnyAsync(x => x.Id == threadId, cancellationToken))
            {
                var thread = ChatThread.CreateNotices(threadId, familyId, recipient.Id, now);
                db.Threads.Add(thread);
                await events.WriteAsync([thread], cancellationToken);
                thread.ClearDomainEvents();
            }

            db.Messages.Add(message);
            await events.WriteAsync([message], cancellationToken);
            message.ClearDomainEvents();
        }
        catch (DbUpdateException)
        {
            // A concurrent request stored the same thread or message first; the notice is stored once either way.
            db.ChangeTracker.Clear();
            if (await db.Messages.AnyAsync(x => x.Id == messageId, cancellationToken)) return NoticeOutcome.Delivered;
            throw;
        }

        return NoticeOutcome.Delivered;
    }

    public async Task<bool> HasNoticeAsync(Guid householdId, string deliveryKey, CancellationToken cancellationToken)
    {
        var messageId = ChatMessageId.From(Derive("message", householdId, deliveryKey));
        return await db.Messages.AsNoTracking().AnyAsync(x => x.Id == messageId, cancellationToken);
    }

    private static Guid Derive(string purpose, Guid householdId, string key) =>
        new(SHA256.HashData(Encoding.UTF8.GetBytes($"notices:{purpose}:{householdId:N}:{key}")).AsSpan(0, 16));
}
