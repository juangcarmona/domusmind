using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class NodeExecutionConfiguration : IEntityTypeConfiguration<NodeExecution>
{
    public void Configure(EntityTypeBuilder<NodeExecution> b)
    {
        b.ToTable("node_executions", OperationDbContext.Schema);
        b.HasKey(e => e.Id);
        b.Property(e => e.Id).HasColumnName("id");
        b.Property(e => e.RootWorkId).HasColumnName("root_work_id");
        b.Property(e => e.RootGeneration).HasColumnName("root_generation");
        b.Property(e => e.OwnerId).HasColumnName("owner_id");
        b.Property(e => e.TargetNodeId).HasColumnName("target_node_id");
        b.Property(e => e.ExecutorNodeId).HasColumnName("executor_node_id");
        b.Property(e => e.ProfileId).HasColumnName("profile_id").HasMaxLength(64).IsRequired();
        b.Property(e => e.EngineVersion).HasColumnName("engine_version").HasMaxLength(64).IsRequired();
        b.Property(e => e.ModelName).HasColumnName("model_name").HasMaxLength(200).IsRequired();
        b.Property(e => e.SpecificationDigest).HasColumnName("specification_digest").HasMaxLength(64).IsRequired();
        b.Property(e => e.Instruction).HasColumnName("instruction").HasMaxLength(4096).IsRequired();
        b.Property(e => e.CreatedAt).HasColumnName("created_at");
        b.Property(e => e.NotAfter).HasColumnName("not_after");
        b.Property(e => e.State).HasColumnName("state").HasConversion<string>().HasMaxLength(20).IsConcurrencyToken();
        b.Property(e => e.Generation).HasColumnName("generation").IsConcurrencyToken();
        b.Property(e => e.LeaseUntil).HasColumnName("lease_until").IsConcurrencyToken();
        b.Property(e => e.StopRequested).HasColumnName("stop_requested").IsConcurrencyToken();
        b.Property(e => e.LastSequence).HasColumnName("last_sequence").IsConcurrencyToken();
        b.Property(e => e.CompletedAt).HasColumnName("completed_at");
        b.Property(e => e.ProcessStopped).HasColumnName("process_stopped");
        b.Property(e => e.StopConfirmedAt).HasColumnName("stop_confirmed_at");
        // Preserve the immutable artifact bytes for exact replay comparison; it is not queried as JSON.
        b.Property(e => e.EvidenceJson).HasColumnName("evidence").HasMaxLength(32768);
        b.Property(e => e.Interpretation).HasColumnName("interpretation").HasMaxLength(16384);
        b.Ignore(e => e.IsTerminal);
        b.HasIndex(e => e.RootWorkId).IsUnique().HasDatabaseName("ux_node_execution_root");
        b.HasIndex(e => new { e.ExecutorNodeId, e.State }).HasDatabaseName("ix_node_execution_claim");
        b.HasOne<OperationNode>().WithMany().HasForeignKey(e => e.ExecutorNodeId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne<OperationNode>().WithMany().HasForeignKey(e => e.TargetNodeId).OnDelete(DeleteBehavior.Restrict);
        b.HasMany(e => e.Progress).WithOne().HasForeignKey(p => p.ExecutionId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class NodeExecutionProgressConfiguration : IEntityTypeConfiguration<NodeExecutionProgress>
{
    public void Configure(EntityTypeBuilder<NodeExecutionProgress> b)
    {
        b.ToTable("node_execution_progress", OperationDbContext.Schema);
        b.HasKey(p => new { p.ExecutionId, p.Sequence });
        b.Property(p => p.ExecutionId).HasColumnName("execution_id");
        b.Property(p => p.Sequence).HasColumnName("sequence");
        b.Property(p => p.Generation).HasColumnName("generation");
        b.Property(p => p.State).HasColumnName("state").HasConversion<string>().HasMaxLength(20);
        b.Property(p => p.ProcessStopped).HasColumnName("process_stopped");
        b.Property(p => p.ObservedAt).HasColumnName("observed_at");
        b.Property(p => p.ReceivedAt).HasColumnName("received_at");
    }
}
