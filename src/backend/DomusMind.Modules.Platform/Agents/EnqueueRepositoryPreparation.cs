using RepositoryPreparationConfirmed = DomusMind.Domain.Operation.Events.RepositoryPreparationConfirmed;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Platform.Queue;

namespace DomusMind.Modules.Platform.Agents;

/// <summary>The persisted confirmation event is the only queue trigger. It carries no private instruction body.</summary>
internal sealed class EnqueueRepositoryPreparation(WorkQueue queue, IConfirmedRepositoryPreparations? preparations = null)
    : IDomainEventHandler<RepositoryPreparationConfirmed>
{
    internal sealed record Payload(Guid Owner, Guid Node, Guid Revision, Guid PreparationId, string SpecificationDigest, string Text);

    public async Task Handle(RepositoryPreparationConfirmed e, CancellationToken ct)
    {
        var preparation = (preparations is null ? null : await preparations.ReadAsync(e.PreparationId, ct))
            ?? throw new InvalidOperationException("Confirmed preparation is unavailable.");
        if (preparation.RootWorkId != e.RootWorkId || preparation.OwnerAccountId != e.OwnerAccountId
            || preparation.NodeId != e.NodeId || preparation.ProfileRevision != e.ProfileRevision
            || preparation.SpecificationDigest != e.SpecificationDigest || preparation.WorkNotAfter != e.WorkNotAfter)
            throw new InvalidOperationException("Confirmation differs from its stored preparation.");
        await queue.EnqueueAsync(new(RepositoryPreparationWork.Kind, OperatorNodeWork.Agent,
            JsonSerializer.Serialize(new Payload(e.OwnerAccountId, e.NodeId, e.ProfileRevision, e.PreparationId,
                e.SpecificationDigest, preparation.Question)), "repository-preparation:" + e.PreparationId.ToString("N"),
            e.WorkNotAfter, 1, Requester: e.OwnerAccountId, WorkId: e.RootWorkId), ct);
    }
}
