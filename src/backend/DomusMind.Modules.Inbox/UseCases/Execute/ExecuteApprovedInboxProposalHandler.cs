using DomusMind.Modules.Inbox.Persistence;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Inbox.Events;
using Microsoft.EntityFrameworkCore;
using DomusMind.Domain.Inbox;

namespace DomusMind.Application.Features.Inbox.Execute;

internal sealed class ExecuteApprovedInboxProposalHandler(ICommandDispatcher commands, DomusMind.Modules.Inbox.Contracts.IInboxProposalExecutor executor, InboxDbContext inboxDb)
    : IDomainEventHandler<InboxProposalApproved>
{
    public async Task Handle(InboxProposalApproved e, CancellationToken ct)
    {
        var item = await inboxDb.Set<InboxItem>().Include(x => x.Proposals)
            .SingleOrDefaultAsync(x => x.Id == InboxItemId.From(e.InboxItemId), ct)
            ?? throw new InvalidOperationException("Approved Inbox item was not found.");
        var proposal = item.Proposals.SingleOrDefault(x => x.Id == e.ProposalId)
            ?? throw new InvalidOperationException("Approved Inbox proposal was not found.");
        if (proposal.Status != "Executing")
            throw new InvalidOperationException($"Approved Inbox proposal has status '{proposal.Status}' instead of 'Executing'.");

        var proposalModel = DomusMind.Application.Features.Inbox.InboxMapping.Map(item).Proposals
            .Single(x => x.ProposalId == e.ProposalId);
        var resultId = await executor.ExecuteAsync(proposalModel, e.FamilyId, e.UserId, ct);
        await commands.Dispatch(new DomusMind.Modules.Inbox.MarkInboxProposalApplied.Command(e.InboxItemId, e.ProposalId,
            resultId, e.UserId), ct);
    }
}
