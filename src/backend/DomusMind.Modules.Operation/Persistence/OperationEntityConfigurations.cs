using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class OperationNodeConfiguration : IEntityTypeConfiguration<OperationNode>
{
    public void Configure(EntityTypeBuilder<OperationNode> builder)
    {
        builder.ToTable("nodes", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.Name).HasColumnName("name").HasMaxLength(63).IsRequired();
        builder.Property(x => x.State).HasColumnName("state").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.CertificateFingerprint).HasColumnName("certificate_fingerprint").HasMaxLength(64);
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.EnrolledAt).HasColumnName("enrolled_at");
        builder.Property(x => x.LastSeenAt).HasColumnName("last_seen_at");
        builder.Property(x => x.ExecutionProfile).HasColumnName("execution_profile").HasMaxLength(64);
        builder.Property(x => x.ExecutionEngineVersion).HasColumnName("execution_engine_version").HasMaxLength(64);
        builder.Property(x => x.ExecutionEngineSha256).HasColumnName("execution_engine_sha256").HasMaxLength(64);
        builder.Property(x => x.ExecutionPolicyHash).HasColumnName("execution_policy_hash").HasMaxLength(64);
        builder.Property(x => x.ExecutionSeenAt).HasColumnName("execution_seen_at");
        builder.Property(x => x.ExecutionReady).HasColumnName("execution_ready");
        builder.Property(x => x.RepositoryWorkspaceJson).HasColumnName("repository_workspace").HasMaxLength(16384);
        builder.Property(x => x.RepositoryPolicyHash).HasColumnName("repository_policy_hash").HasMaxLength(64);
        builder.Property(x => x.RepositoryRuntimeHash).HasColumnName("repository_runtime_hash").HasMaxLength(64);
        builder.Property(x => x.RepositorySeenAt).HasColumnName("repository_seen_at");
        builder.Property(x => x.RepositoryReady).HasColumnName("repository_ready");
        builder.Property(x => x.ApplicationTargetJson).HasColumnName("application_target").HasMaxLength(4096);
        builder.Property(x => x.ApplicationPolicyHash).HasColumnName("application_policy_hash").HasMaxLength(64);
        builder.Property(x => x.ApplicationSeenAt).HasColumnName("application_seen_at");
        builder.Property(x => x.ApplicationReady).HasColumnName("application_ready");
        builder.HasIndex(x => x.Name).IsUnique().HasDatabaseName("ux_nodes_name");
        builder.HasIndex(x => x.CertificateFingerprint).IsUnique().HasDatabaseName("ux_nodes_certificate_fingerprint");
    }
}

internal sealed class EnrolmentTokenConfiguration : IEntityTypeConfiguration<EnrolmentToken>
{
    public void Configure(EntityTypeBuilder<EnrolmentToken> builder)
    {
        builder.ToTable("enrolment_tokens", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.TokenHash).HasColumnName("token_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ExpiresAt).HasColumnName("expires_at").IsRequired();
        builder.Property(x => x.UsedAt).HasColumnName("used_at").IsConcurrencyToken();
        builder.HasIndex(x => x.TokenHash).IsUnique().HasDatabaseName("ux_enrolment_tokens_token_hash");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class CapabilityConfiguration : IEntityTypeConfiguration<Capability>
{
    public void Configure(EntityTypeBuilder<Capability> builder)
    {
        builder.ToTable("capabilities", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").HasMaxLength(64);
        builder.Property(x => x.Kind).HasColumnName("kind").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(x => x.DefinitionHash).HasColumnName("definition_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Version).HasColumnName("version").IsRequired();
    }
}

internal sealed class NodeGrantConfiguration : IEntityTypeConfiguration<NodeGrant>
{
    public void Configure(EntityTypeBuilder<NodeGrant> builder)
    {
        builder.ToTable("node_grants", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.CapabilityId).HasColumnName("capability_id").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReviewedDefinitionHash).HasColumnName("reviewed_definition_hash").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ReviewedBy).HasColumnName("reviewed_by").HasMaxLength(200).IsRequired();
        builder.Property(x => x.ReviewedAt).HasColumnName("reviewed_at").IsRequired();
        builder.Property(x => x.State).HasColumnName("state").HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.HasIndex(x => new { x.NodeId, x.CapabilityId }).IsUnique().HasDatabaseName("ux_node_grants_node_capability");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Capability>().WithMany().HasForeignKey(x => x.CapabilityId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class NodeWorkRequestConfiguration : IEntityTypeConfiguration<NodeWorkRequest>
{
    public void Configure(EntityTypeBuilder<NodeWorkRequest> builder)
    {
        builder.ToTable("node_requests", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.CapabilityId).HasColumnName("capability_id").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ParametersJson).HasColumnName("parameters").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.RequestedBy).HasColumnName("requested_by").HasMaxLength(200).IsRequired();
        builder.Property(x => x.ConfirmationId).HasColumnName("confirmation_id");
        builder.Property(x => x.IdempotencyKey).HasColumnName("idempotency_key").HasMaxLength(64).IsRequired();
        builder.Property(x => x.State).HasColumnName("state").HasConversion<string>().HasMaxLength(20).IsRequired().IsConcurrencyToken();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.ClaimedAt).HasColumnName("claimed_at");
        builder.Property(x => x.LeaseUntil).HasColumnName("lease_until");
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        builder.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(40);
        builder.HasIndex(x => x.IdempotencyKey).IsUnique().HasDatabaseName("ux_node_requests_idempotency_key");
        builder.HasIndex(x => new { x.NodeId, x.State }).HasDatabaseName("ix_node_requests_node_state");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Capability>().WithMany().HasForeignKey(x => x.CapabilityId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ChangeConfirmationConfiguration : IEntityTypeConfiguration<ChangeConfirmation>
{
    public void Configure(EntityTypeBuilder<ChangeConfirmation> builder)
    {
        builder.ToTable("change_confirmations", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.CapabilityId).HasColumnName("capability_id").HasMaxLength(64).IsRequired();
        builder.Property(x => x.ChangeText).HasColumnName("change_text").HasMaxLength(1000).IsRequired();
        builder.Property(x => x.ConfirmedBy).HasColumnName("confirmed_by").HasMaxLength(200).IsRequired();
        builder.Property(x => x.ConfirmedAt).HasColumnName("confirmed_at").IsRequired();
        builder.Property(x => x.UsedAt).HasColumnName("used_at").IsConcurrencyToken();
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Capability>().WithMany().HasForeignKey(x => x.CapabilityId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class ObservationConfiguration : IEntityTypeConfiguration<Observation>
{
    public void Configure(EntityTypeBuilder<Observation> builder)
    {
        builder.ToTable("observations", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.CapabilityId).HasColumnName("capability_id").HasMaxLength(64).IsRequired();
        builder.Property(x => x.RequestId).HasColumnName("request_id").IsRequired();
        builder.Property(x => x.ValueJson).HasColumnName("value").HasColumnType("jsonb").IsRequired();
        builder.Property(x => x.Source).HasColumnName("source").HasMaxLength(200).IsRequired();
        builder.Property(x => x.ObservedAt).HasColumnName("observed_at").IsRequired();
        builder.Property(x => x.ReceivedAt).HasColumnName("received_at").IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReasonCode).HasColumnName("reason_code").HasMaxLength(80);
        builder.Property(x => x.PolicyVersion).HasColumnName("policy_version").HasMaxLength(80).IsRequired();
        builder.Property(x => x.PolicyHash).HasColumnName("policy_hash").HasMaxLength(80).IsRequired();
        builder.HasIndex(x => x.RequestId).IsUnique().HasDatabaseName("ux_observations_request_id");
        builder.HasIndex(x => new { x.NodeId, x.CapabilityId, x.ReceivedAt }).HasDatabaseName("ix_observations_node_capability_received");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<Capability>().WithMany().HasForeignKey(x => x.CapabilityId).OnDelete(DeleteBehavior.Restrict);
    }
}

internal sealed class RecipeApprovalConfiguration : IEntityTypeConfiguration<RecipeApproval>
{
    public void Configure(EntityTypeBuilder<RecipeApproval> builder)
    {
        builder.ToTable("recipe_approvals", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.Folder).HasColumnName("folder").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Recipe).HasColumnName("recipe").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Version).HasColumnName("version").HasMaxLength(300).IsRequired();
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(300).IsRequired();
        builder.Property(x => x.Digest).HasColumnName("digest").HasMaxLength(64).IsRequired();
        builder.Property(x => x.MaximumChanges).HasColumnName("maximum_changes").IsRequired();
        builder.Property(x => x.RunAt).HasColumnName("run_at");
        builder.Property(x => x.TimeZoneId).HasColumnName("time_zone").HasMaxLength(100);
        builder.Property(x => x.NextRunAt).HasColumnName("next_run_at").IsConcurrencyToken();
        builder.Property(x => x.ApprovedBy).HasColumnName("approved_by").IsRequired();
        builder.Property(x => x.FamilyId).HasColumnName("family_id");
        builder.Property(x => x.ApprovedAt).HasColumnName("approved_at").IsRequired();
        builder.Property(x => x.StoppedAt).HasColumnName("stopped_at");
        builder.Property(x => x.EndedAt).HasColumnName("ended_at");
        builder.Ignore(x => x.MayRun);
        builder.HasIndex(x => new { x.NodeId, x.Recipe }).IsUnique().HasFilter("ended_at IS NULL").HasDatabaseName("ux_recipe_approvals_node_recipe");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class RecipeRunConfiguration : IEntityTypeConfiguration<RecipeRun>
{
    public void Configure(EntityTypeBuilder<RecipeRun> builder)
    {
        builder.ToTable("recipe_runs", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id");
        builder.Property(x => x.ApprovalId).HasColumnName("approval_id");
        builder.Property(x => x.NodeId).HasColumnName("node_id").IsRequired();
        builder.Property(x => x.Folder).HasColumnName("folder").HasMaxLength(40).IsRequired();
        builder.Property(x => x.Digest).HasColumnName("digest").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Applies).HasColumnName("applies").IsRequired();
        builder.Property(x => x.DueAt).HasColumnName("due_at");
        builder.Property(x => x.RequestId).HasColumnName("request_id");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at").IsRequired();
        builder.Property(x => x.CompletedAt).HasColumnName("completed_at");
        builder.Property(x => x.Outcome).HasColumnName("outcome").HasMaxLength(20);
        builder.Property(x => x.Reason).HasColumnName("reason").HasMaxLength(80);
        builder.Property(x => x.Changed).HasColumnName("changed").IsRequired();
        builder.Property(x => x.Kept).HasColumnName("kept").IsRequired();
        builder.Property(x => x.Failed).HasColumnName("failed").IsRequired();
        builder.Property(x => x.NotifiedAt).HasColumnName("notified_at");
        builder.HasIndex(x => new { x.ApprovalId, x.DueAt }).IsUnique().HasDatabaseName("ux_recipe_runs_approval_due");
        builder.HasIndex(x => new { x.NodeId, x.CreatedAt }).HasDatabaseName("ix_recipe_runs_node_created");
        builder.HasOne<OperationNode>().WithMany().HasForeignKey(x => x.NodeId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<RecipeApproval>().WithMany().HasForeignKey(x => x.ApprovalId).OnDelete(DeleteBehavior.Cascade);
    }
}
