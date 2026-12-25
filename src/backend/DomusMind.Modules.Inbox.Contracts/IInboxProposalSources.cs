namespace DomusMind.Modules.Inbox.Contracts;

public sealed record InboxPlanDraft(string Title, string? Description);
public sealed record InboxListItemDraft(string Name, string? Note);

public interface IInboxProposalSources
{
    Task<bool> IsHouseholdThreadAsync(Guid threadId, CancellationToken cancellationToken);
    Task<string?> GetSourceMessageTextAsync(Guid messageId, CancellationToken cancellationToken);
    Task<InboxPlanDraft?> GetPlanDraftAsync(Guid planId, Guid familyId, CancellationToken cancellationToken);
    Task<InboxListItemDraft?> GetListItemDraftAsync(Guid listId, Guid itemId, Guid familyId,
        CancellationToken cancellationToken);
}
