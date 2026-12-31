using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Operation;
using DomusMind.Modules.Operation.Contracts;
using DomusMind.Modules.Operation.Domain;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Node.Execution;
using DomusMind.Node.Protocol;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Operation;

public sealed partial class OperationMigrationPostgreSqlTests
{
    private sealed partial class PreparationWorld
    {
        internal readonly ApplicationProfiles ApplicationProfiles = new();
        internal RepositoryApplicationTarget ApplicationTarget = null!;
        internal Guid ApplicationPreparationId;
        internal string ApplicationArtifact = "";
        internal string ApplicationPolicy = new('a', 64);

        /// <summary>Contract fixture: persisted successful preparation evidence is synthetic; it does not qualify a real CLI or model.</summary>
        internal async Task EnableApplicationAsync(Func<RepositorySourceSnapshot, RepositorySourceSnapshot>? sourceTransform = null,
            Func<RepositoryPreparationArtifact, RepositoryPreparationArtifact>? artifactTransform = null, bool complete = true)
        {
            var source = new RepositorySourceSnapshot(1, Metadata.WorkspaceId, Metadata.RepositoryFullName, Metadata.RepositoryId,
                Metadata.BaseRevision, "node-test-v1", Metadata.TestRecipeSha256, ["src/example.js"], [new("src/example.js", "export const value = 1;\n")]);
            source = sourceTransform?.Invoke(source) ?? source;
            Metadata = RepositorySnapshot.Metadata(source); await AdvertiseAsync();
            var preview = await ProposeAsync(Guid.NewGuid()); ApplicationPreparationId = preview.Id;
            await ConfirmAsync(preview.Id, preview.SpecificationDigest); var principal = await ClaimAsync();
            await RequestAsync(principal); var offer = (await ClaimNodeAsync())!;
            var now = Clock.GetUtcNow();
            var artifact = RepositoryArtifact.Capture(offer.Execution.ExecutionId, source, Metadata.SourceSha256,
                [new("src/example.js", "export const value = 2;\n")],
                new(Metadata.TestRecipeSha256, "exited", 0, now, now, new string('b', 64), RepositoryPreparationProtocol.TestCommand), null);
            artifact = artifactTransform?.Invoke(artifact) ?? artifact;
            RepositoryArtifactRules.Valid(artifact).Should().BeTrue("the eligibility fixture must be a valid privately reviewable artifact");
            ApplicationArtifact = RepositoryArtifact.Digest(artifact);
            await CaptureAsync(offer.Execution.ExecutionId, new(offer.Execution.Generation, ApplicationArtifact, artifact));
            if (complete)
            await using (var scope = new PreparationScope(this))
            {
                var diagnoses = new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock);
                var succeeded = artifact.Test.Outcome == "exited" && artifact.Test.ExitCode == 0;
                (await new AttachPreparationReceipt.Handler(scope.Operation, scope.Authority, scope.Leases, diagnoses, Clock)
                    .Handle(new(Profiles.Value!.NodeId, offer.Execution.ExecutionId, offer.Execution.Generation, ApplicationArtifact), default)).Should().Be(succeeded);
                var e = await scope.Operation.Executions.SingleAsync();
                e.Record(1, e.Generation, succeeded ? ExecutionState.Succeeded : ExecutionState.Failed, true, now, now).Should().BeTrue(); await scope.Operation.SaveChangesAsync();
                if (succeeded) await scope.Queue.CompleteAsync(new(principal.ItemId), principal.Generation,
                    JsonSerializer.Serialize(new { answer = "synthetic stored preparation receipt" }), default);
            }
            Options.CurrentValue.RepositoryApplicationEnabled = true;
            ApplicationProfiles.Value = new(Profiles.Value!.OwnerAccountId, Profiles.Value.NodeId, Guid.NewGuid());
            ApplicationTarget = new(1, Guid.NewGuid(), Guid.NewGuid(), "Synthetic target", Metadata.RepositoryFullName, Metadata.RepositoryId,
                Metadata.BaseRevision, "src/example.js", Convert.ToHexStringLower(System.Security.Cryptography.SHA256.HashData(System.Text.Encoding.UTF8.GetBytes(source.Files[0].Content))), new string('e', 64));
            await using (var operation = Operation())
            {
                var capability = await operation.Capabilities.SingleAsync(c => c.Id == RepositoryApplicationProtocol.Profile);
                operation.Grants.Add(new NodeGrant { Id = Guid.NewGuid(), NodeId = Profiles.Value.NodeId, CapabilityId = capability.Id,
                    ReviewedDefinitionHash = capability.DefinitionHash, ReviewedBy = "synthetic operator", ReviewedAt = now, State = GrantState.Granted });
                await operation.SaveChangesAsync();
            }
            await AdvertiseApplicationAsync();
        }
        internal async Task AdvertiseApplicationAsync()
        {
            await using var operation = Operation();
            await new ReportApplicationAvailability.Handler(operation, Clock).Handle(new(Profiles.Value!.NodeId,
                new(1, true, RepositoryApplicationProtocol.Profile, ApplicationPolicy, ApplicationTarget)), default);
        }
        internal async Task ApplicationUnavailableAsync(string? policy = null)
        {
            await using var operation = Operation();
            await new ReportApplicationAvailability.Handler(operation, Clock).Handle(new(Profiles.Value!.NodeId,
                new(1, false, RepositoryApplicationProtocol.Profile, policy ?? ApplicationPolicy, null)), default);
        }
        internal async Task<RepositoryApplicationPreview> ProposeApplicationAsync(Guid id)
        {
            await using var scope = new PreparationScope(this);
            return await new ProposeRepositoryApplication.Handler(User, ApplicationProfiles, scope.Applications, scope.Evidence,
                scope.Operation, scope.Mutations, scope.Events, Clock).Handle(new(new(id, ApplicationPreparationId,
                    ApplicationProfiles.Value!.Revision, ApplicationArtifact)), default);
        }
        internal async Task<RepositoryApplicationAccepted> ConfirmApplicationAsync(Guid id, string digest)
        {
            await using var scope = new PreparationScope(this);
            return await new DomusMind.Modules.Operation.ConfirmRepositoryApplication.Handler(User, ApplicationProfiles, scope.Applications,
                scope.Evidence, scope.Operation, scope.Mutations, scope.Events, Clock).Handle(new(id, digest), default);
        }
        internal async Task<RepositoryApplicationProgress> RequestApplicationAsync(AgentPrincipal principal)
        {
            await using var scope = new PreparationScope(this);
            return await new RequestRepositoryApplication.Handler(scope.Operation, scope.Applications, scope.Leases,
                scope.Authority, scope.ApplicationAuthority, Clock).Handle(new(principal), default);
        }
        internal async Task<RepositoryApplicationOffer?> ClaimApplicationNodeAsync()
        {
            await using var scope = new PreparationScope(this);
            var diagnoses = new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock);
            return (await new ClaimRepositoryApplication.Handler(scope.Operation, scope.Applications, diagnoses, scope.Authority, scope.Leases, Clock)
                .Handle(new(Profiles.Value!.NodeId, new(1, RepositoryApplicationProtocol.Profile, RepositoryApplicationProtocol.Operation)), default)).Offer;
        }
        internal async Task AssertNoApplicationModelsAsync(AgentPrincipal p)
        {
            await using var scope = new PreparationScope(this);
            var calls = new WorkModelCalls(scope.Queue, scope.Authority);
            (await calls.RoutingOfAsync(p.ItemId, p.Generation, default)).Should().BeNull();
            (await calls.TryChargeCallAsync(p.ItemId, p.Generation, default)).Should().BeFalse();
            await using var platform = Platform();
            (await platform.WorkBudgets.SingleAsync(b => b.RootId == new DomusMind.Modules.Platform.Persistence.WorkItemId(p.RootId))).ModelCallsUsed.Should().Be(0);
        }
        internal async Task<bool> ObserveApplicationAsync(RepositoryApplicationOffer offer, string outcome)
        {
            var e = offer.Execution;
            var receipt = new RepositoryApplicationReceipt(1, e.ExecutionId, e.Generation, offer.PreparationExecutionId, offer.ArtifactSha256,
                offer.TargetId, offer.TargetRevision, ApplicationTarget.BaseRevision, ApplicationTarget.SourcePath, offer.BeforeSha256,
                offer.AfterSha256, offer.AfterSha256, ApplicationTarget.BaseRevision, outcome, true, Clock.GetUtcNow());
            await using (var scope = new PreparationScope(this))
                await new StoreApplicationReceipt.Handler(scope.Operation, scope.Mutations, scope.Events, Clock)
                    .Handle(new(Profiles.Value!.NodeId, e.ExecutionId, new(e.Generation, receipt)), default);
            await using (var scope = new PreparationScope(this))
            {
                var diagnoses = new OperatorNodeExecutionAccess(scope.Operation, new OperatorNodeReadAccess(scope.Operation), Options, Clock);
                return await new AttachApplicationReceipt.Handler(scope.Operation, scope.Authority, scope.Leases, diagnoses, Clock)
                    .Handle(new(Profiles.Value!.NodeId, e.ExecutionId, e.Generation), default);
            }
        }
        private sealed partial class PreparationScope
        {
            internal OperatorApplicationAccess Applications = null!;
            internal ApplicationPreparationEvidence Evidence = null!;
            internal RepositoryApplicationAuthority ApplicationAuthority = null!;
            private void InitializeApplication(PreparationWorld world)
            {
                Applications = new(Operation, world.Options, world.Clock);
                Evidence = new(Operation, world.Profiles, Access, new RepositoryPreparationWorkAccess(Queue));
                ApplicationAuthority = new(Operation, world.ApplicationProfiles, Applications, Evidence, new ConfirmedRepositoryApplications(Operation));
            }
        }
    }
    private sealed class ApplicationProfiles : IRepositoryApplicationProfile
    {
        internal ApplicationOperatorProfile? Value;
        public ApplicationOperatorProfile? Current(Guid owner) => Value is { } p && p.OwnerAccountId == owner ? p : null;
    }
}
