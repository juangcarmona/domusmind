using System.Text.Json;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Modules.Operation.Persistence;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Operation;

/// <summary>Only current work with a verified captured artifact may gain the reference required for successful completion.</summary>
internal static class AttachPreparationReceipt
{
    internal sealed record Command(Guid NodeId, Guid ExecutionId, long Generation, string ArtifactSha256) : ICommand<bool>;
    internal sealed class Handler(OperationDbContext db, IAgentAuthority authority, IWorkLeases leases,
        OperatorNodeExecutionAccess diagnoses, TimeProvider clock) : ICommandHandler<Command, bool>
    {
        public async Task<bool> Handle(Command command, CancellationToken ct)
        {
            var execution = await db.Executions.SingleOrDefaultAsync(e => e.Id == command.ExecutionId && e.ExecutorNodeId == command.NodeId
                && e.ProfileId == RepositoryPreparationProtocol.Profile, ct);
            if (execution is null || execution.Generation != command.Generation
                || !await ExecutionAuthority.IsCurrentAsync(execution, authority, leases, diagnoses, ct)) return false;
            var preparation = await db.RepositoryPreparations.AsNoTracking().SingleOrDefaultAsync(p => p.RootWorkId == execution.RootWorkId
                && p.OwnerAccountId == execution.OwnerId && p.ArtifactExecutionId == execution.Id, ct);
            if (preparation?.ArtifactJson is null || preparation.ArtifactSha256 != command.ArtifactSha256) return false;
            var artifact = JsonSerializer.Deserialize(preparation.ArtifactJson, RepositoryPreparationJson.Default.RepositoryPreparationArtifact);
            if (!RepositoryArtifactRules.Valid(artifact) || artifact!.Test.Outcome != "exited" || artifact.Test.ExitCode != 0) return false;
            var reference = new RepositoryArtifactReference(preparation.Id, preparation.ArtifactSha256, artifact.Changes.Length, artifact.Test.Outcome, artifact.Test.ExitCode);
            var summary = $"Repository preparation captured: {artifact.Changes.Length} changed files; {RepositoryPreparationProtocol.TestCommand} exited 0.";
            if (!execution.AttachArtifact(command.Generation, JsonSerializer.Serialize(reference, RepositoryPreparationJson.Default.RepositoryArtifactReference), summary, clock.GetUtcNow()))
                return false;
            await db.SaveChangesAsync(ct);
            return true;
        }
    }
}
