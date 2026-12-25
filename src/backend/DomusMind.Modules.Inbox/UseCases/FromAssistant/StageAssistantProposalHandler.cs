using DomusMind.Modules.Inbox.Contracts;
using DomusMind.Modules.Inbox.Persistence;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Domain.Chats.Events;
using DomusMind.Domain.Family;
using DomusMind.Domain.Inbox;

namespace DomusMind.Application.Features.Inbox.FromAssistant;

internal sealed class StageAssistantProposalHandler(IInboxProposalSources sources, IEventLogWriter events,
    IFamilyAuthorizationService authorization, InboxDbContext inboxDb) : IDomainEventHandler<AssistantProposalRequested>
{
    public async Task Handle(AssistantProposalRequested request, CancellationToken ct)
    {
        if (!await sources.IsHouseholdThreadAsync(request.ChatThreadId, ct)) return;
        if (!await authorization.CanAccessFamilyAsync(request.RequestingUserId, request.FamilyId, ct))
            throw new UnauthorizedAccessException();

        var sourceText = await sources.GetSourceMessageTextAsync(request.SourceMessageId, ct)
            ?? throw new InvalidOperationException("The source Chat message for an assistant proposal was not found.");
        var proposal = await BuildProposalAsync(request, ct);
        var item = InboxItem.CaptureAssistantProposal(InboxItemId.New(), FamilyId.From(request.FamilyId),
            request.RequestingUserId, sourceText, request.OccurredAtUtc, request.SourceMessageId,
            request.ProviderName, request.ProviderHosting, request.FallbackOccurred);
        item.SetProposals([proposal]);
        inboxDb.Set<InboxItem>().Add(item);
        await events.WriteAsync([item], ct);
        item.ClearDomainEvents();
    }

    private async Task<InboxProposal> BuildProposalAsync(AssistantProposalRequested request, CancellationToken ct)
    {
        var p = request.Proposal;
        var type = p.Type switch
        {
            "CreatePlan" => "Plan",
            "UpdatePlan" => "PlanUpdate",
            "AddListItem" => "ListItemAdd",
            "UpdateListItem" => "ListItemUpdate",
            _ => throw new InvalidOperationException("Unsupported assistant proposal type.")
        };

        var title = p.Title;
        var description = p.Description;
        string? targetPlanTitle = null;
        Guid? targetPlanId = null;
        Guid? targetListId = null;
        Guid? targetItemId = null;
        if (type == "PlanUpdate")
        {
            var planId = p.TargetId ?? throw new InvalidOperationException("A Plan update proposal needs a target Plan.");
            targetPlanId = planId;
            var plan = await sources.GetPlanDraftAsync(planId, request.FamilyId, ct)
                ?? throw new InvalidOperationException("The Plan selected for an assistant proposal no longer exists.");
            title ??= plan.Title;
            description ??= plan.Description;
            targetPlanTitle = plan.Title;
        }
        else if (type is "ListItemAdd" or "ListItemUpdate")
        {
            var listId = p.TargetId ?? throw new InvalidOperationException("A List Item proposal needs a target List.");
            targetListId = listId;
            description = p.Note ?? p.Description;
            if (type == "ListItemUpdate")
            {
                targetItemId = p.ItemId;
                var current = await sources.GetListItemDraftAsync(listId, targetItemId!.Value,
                    request.FamilyId, ct) ?? throw new InvalidOperationException(
                        "The List Item selected for an assistant proposal no longer exists.");
                title ??= current.Name;
                description ??= current.Note;
            }
        }

        return InboxProposal.Create(type, title ?? throw new InvalidOperationException("A complete assistant proposal needs a title."),
            description, p.Date, p.Time, p.EndDate, p.EndTime, null, null,
            targetPlanTitle, null, targetPlanId, targetListId, targetItemId, p.Quantity);
    }
}
