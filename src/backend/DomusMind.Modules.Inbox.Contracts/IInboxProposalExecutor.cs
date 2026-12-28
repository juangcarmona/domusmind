namespace DomusMind.Modules.Inbox.Contracts;

public interface IInboxProposalExecutor
{
    Task<Guid> ExecuteAsync(InboxProposalModel proposal, Guid familyId, Guid userId,
        CancellationToken cancellationToken);
}
