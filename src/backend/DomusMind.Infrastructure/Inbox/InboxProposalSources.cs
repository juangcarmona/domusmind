using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Chats;
using DomusMind.Domain.Chats.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Inbox.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Inbox;

internal sealed class InboxProposalSources(IDomusMindDbContext db, IListProposalReader lists) : IInboxProposalSources
{
    public async Task<bool> IsHouseholdThreadAsync(Guid threadId, CancellationToken ct)
    {
        var thread = await db.Set<ChatThread>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ChatThreadId.From(threadId), ct);
        return thread?.Kind == "Household";
    }

    public async Task<string?> GetSourceMessageTextAsync(Guid messageId, CancellationToken ct) =>
        (await db.Set<ChatMessage>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == ChatMessageId.From(messageId), ct))?.Text;

    public async Task<InboxPlanDraft?> GetPlanDraftAsync(Guid planId, Guid familyId, CancellationToken ct)
    {
        var plan = await db.Set<CalendarEvent>().AsNoTracking()
            .SingleOrDefaultAsync(x => x.Id == CalendarEventId.From(planId)
                && x.FamilyId == FamilyId.From(familyId), ct);
        return plan is null ? null : new InboxPlanDraft(plan.Title.Value, plan.Description);
    }

    public async Task<InboxListItemDraft?> GetListItemDraftAsync(Guid listId, Guid itemId, Guid familyId,
        CancellationToken ct)
    {
        var list = await lists.FindAsync(familyId, listId, true, ct);
        if (list is null)
            throw new InvalidOperationException("The List selected for an assistant proposal no longer exists.");
        var item = list.Items.SingleOrDefault(x => x.Id == itemId);
        if (item is null)
            throw new InvalidOperationException("The List Item selected for an assistant proposal no longer exists.");
        return new InboxListItemDraft(item.Name, item.Note);
    }
}
