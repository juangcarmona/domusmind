using DomusMind.Modules.Chats.Contracts;

namespace DomusMind.Modules.Chats;

internal enum AssistantIntent
{
    HouseholdTimeline,
    UpcomingPlans,
    TasksDueSoon,
    Responsibilities,
    Lists
}

internal interface IAssistantIntentClassifier
{
    AssistantIntent Classify(string question);
}

internal interface IAssistantToolRouter
{
    Task<string> GetAuthorizedContextAsync(AssistantIntent intent, Guid familyId, Guid userId,
        CancellationToken cancellationToken);
    Task<bool> IsProposalTargetAuthorizedAsync(AssistantActionProposal proposal, Guid familyId,
        Guid userId, CancellationToken cancellationToken);
}
