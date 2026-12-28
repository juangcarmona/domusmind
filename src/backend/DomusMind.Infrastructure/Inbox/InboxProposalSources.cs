using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Chats.Contracts;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Inbox.Contracts;

namespace DomusMind.Infrastructure.Inbox;

internal sealed class InboxProposalSources(ICalendarPlanReader plans, IListProposalReader lists, IChatSourceReader chats) : IInboxProposalSources
{
    public Task<bool> IsHouseholdThreadAsync(Guid threadId, CancellationToken ct) =>
        chats.IsHouseholdThreadAsync(threadId, ct);

    public Task<string?> GetSourceMessageTextAsync(Guid messageId, CancellationToken ct) =>
        chats.GetMessageTextAsync(messageId, ct);

    public async Task<InboxPlanDraft?> GetPlanDraftAsync(Guid planId, Guid familyId, CancellationToken ct)
    {
        var plan = await plans.FindAsync(familyId, planId, ct);
        return plan is null ? null : new InboxPlanDraft(plan.Title, plan.Description);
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
