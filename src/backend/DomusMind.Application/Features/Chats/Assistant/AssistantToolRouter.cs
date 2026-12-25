using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Application.Features.Calendar.GetFamilyPlans;
using DomusMind.Application.Features.Family.GetHouseholdTimeline;
using DomusMind.Contracts.Calendar;
using DomusMind.Contracts.Family;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Family;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Modules.Responsibilities.Contracts;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Features.Chats.Assistant;

public sealed class AssistantToolRouter(IQueryDispatcher queries, IDomusMindDbContext db,
    IAssistantListReader lists,
    IFamilyAuthorizationService authorization,
    IHouseholdResponsibilityReader responsibilities) : IAssistantToolRouter
{
    public async Task<string> GetAuthorizedContextAsync(AssistantIntent intent, Guid familyId, Guid userId,
        CancellationToken cancellationToken)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, cancellationToken))
            throw new UnauthorizedAccessException();
        var today = DateOnly.FromDateTime(DateTime.UtcNow);
        object result = intent switch
        {
            AssistantIntent.Responsibilities => await responsibilities.GetVisibilityAsync(
                familyId, userId, cancellationToken),
            AssistantIntent.HouseholdTimeline or AssistantIntent.TasksDueSoon => await queries.Dispatch(
                new GetHouseholdTimelineQuery(familyId, userId), cancellationToken),
            AssistantIntent.Lists => await GetListsAsync(familyId, cancellationToken),
            _ => await queries.Dispatch(new GetFamilyPlansQuery(familyId, null, today, today.AddDays(90), userId),
                cancellationToken)
        };

        if (intent == AssistantIntent.TasksDueSoon && result is HouseholdTimelineResponse timeline)
            result = timeline.Entries.Where(x => x.EntryType == "Task").ToArray();
        return JsonSerializer.Serialize(result);
    }

    public async Task<bool> IsProposalTargetAuthorizedAsync(AssistantActionProposal proposal, Guid familyId,
        Guid userId, CancellationToken cancellationToken)
    {
        if (!await authorization.CanAccessFamilyAsync(userId, familyId, cancellationToken)) return false;
        if (proposal.Type == "CreatePlan") return true;
        if (!Guid.TryParse(proposal.TargetId, out var targetId)) return false;

        if (proposal.Type == "UpdatePlan")
            return await db.Set<CalendarEvent>().AsNoTracking().AnyAsync(x => x.Id.Value == targetId
                && x.FamilyId == FamilyId.From(familyId) && x.Status != EventStatus.Cancelled, cancellationToken);

        if (proposal.Type is "AddListItem" or "UpdateListItem")
        {
            if (proposal.Type == "AddListItem")
                return await lists.IsActiveTargetAsync(familyId, targetId, null, cancellationToken);
            return Guid.TryParse(proposal.ItemId, out var itemId)
                && await lists.IsActiveTargetAsync(familyId, targetId, itemId, cancellationToken);
        }

        return false;
    }

    private async Task<object> GetListsAsync(Guid familyId, CancellationToken ct)
    {
        return await lists.GetListsAsync(familyId, ct);
    }
}
