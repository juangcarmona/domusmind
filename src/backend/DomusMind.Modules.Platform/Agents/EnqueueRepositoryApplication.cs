using RepositoryApplicationConfirmed = DomusMind.Domain.Operation.Events.RepositoryApplicationConfirmed;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

internal sealed class EnqueueRepositoryApplication(WorkQueue queue, IConfirmedRepositoryApplications? applications = null)
    : IDomainEventHandler<RepositoryApplicationConfirmed>
{
    internal sealed record Payload(Guid Owner, Guid Node, Guid Revision, Guid ApplicationId, string SpecificationDigest);
    public async Task Handle(RepositoryApplicationConfirmed e, CancellationToken ct)
    {
        var application = applications is null ? null : await applications.ReadAsync(e.ApplicationId, ct);
        if (application is null || application.RootWorkId != e.RootWorkId || application.OwnerAccountId != e.OwnerAccountId
            || application.NodeId != e.NodeId || application.ProfileRevision != e.ProfileRevision
            || application.SpecificationDigest != e.SpecificationDigest || application.WorkNotAfter != e.WorkNotAfter)
            throw new InvalidOperationException("Confirmation differs from its stored application.");
        await queue.EnqueueAsync(new(RepositoryApplicationWork.Kind, OperatorNodeWork.Agent,
            JsonSerializer.Serialize(new Payload(e.OwnerAccountId, e.NodeId, e.ProfileRevision, e.ApplicationId, e.SpecificationDigest)),
            "repository-application:" + e.ApplicationId.ToString("N"), e.WorkNotAfter, 1, Requester: e.OwnerAccountId, WorkId: e.RootWorkId), ct);
    }
}
