using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

internal static class AttachApplicationReceipt
{
    internal sealed record Command(Guid NodeId, Guid ExecutionId, long Generation) : ICommand<bool>;
    internal sealed class Handler(OperationDbContext db, IAgentAuthority authority, IWorkLeases leases,
        OperatorNodeExecutionAccess diagnoses, TimeProvider clock) : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken ct)
        {
            var e = await db.Executions.SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId
                && e.ProfileId == RepositoryApplicationProtocol.Profile, ct);
            if (e is null || e.Generation != command.Generation || !await ExecutionAuthority.IsCurrentAsync(e, authority, leases, diagnoses, ct)) return false;
            var p = await db.RepositoryApplications.AsNoTracking().SingleOrDefaultAsync(p => p.RootWorkId == e.RootWorkId
                && p.OwnerAccountId == e.OwnerId && p.ReceiptExecutionId == e.Id, ct);
            if (p?.ReceiptJson is null || !RepositoryApplicationRules.Receipt(JsonSerializer.Deserialize(p.ReceiptJson,
                RepositoryApplicationJson.Default.RepositoryApplicationReceipt))) return false;
            var r = JsonSerializer.Deserialize(p.ReceiptJson, RepositoryApplicationJson.Default.RepositoryApplicationReceipt)!;
            if (r.Outcome != "applied" || !r.OperationFinished) return false;
            var summary = $"Applied reviewed artifact {r.ArtifactSha256} to {r.SourcePath}; observed file {r.ObservedSha256} at base {r.ObservedBaseRevision}.";
            if (!e.AttachArtifact(command.Generation, p.ReceiptJson, summary, clock.GetUtcNow())) return false;
            await db.SaveChangesAsync(ct); return true;
        }
    }
}
