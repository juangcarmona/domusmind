using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class WorkBudgetConfiguration : IEntityTypeConfiguration<WorkBudget>
{
    public void Configure(EntityTypeBuilder<WorkBudget> builder)
    {
        builder.ToTable("work_budgets", t => t.HasCheckConstraint(
            "ck_work_budgets_within_limits",
            "model_calls_used BETWEEN 0 AND model_calls_limit AND tokens_used BETWEEN 0 AND tokens_limit AND children_used BETWEEN 0 AND children_limit"));
        builder.HasKey(x => x.RootId);
        builder.Property(x => x.RootId).HasColumnName("root_id").HasConversion(id => id.Value, v => new WorkItemId(v)).ValueGeneratedNever();
        builder.Property(x => x.ModelCallsLimit).HasColumnName("model_calls_limit");
        builder.Property(x => x.ModelCallsUsed).HasColumnName("model_calls_used");
        builder.Property(x => x.TokensLimit).HasColumnName("tokens_limit");
        builder.Property(x => x.TokensUsed).HasColumnName("tokens_used");
        builder.Property(x => x.ChildrenLimit).HasColumnName("children_limit");
        builder.Property(x => x.ChildrenUsed).HasColumnName("children_used");
        builder.HasOne<WorkItem>().WithOne().HasForeignKey<WorkBudget>(x => x.RootId).OnDelete(DeleteBehavior.Cascade);
    }
}

internal sealed class WorkContributionConfiguration : IEntityTypeConfiguration<WorkContribution>
{
    public void Configure(EntityTypeBuilder<WorkContribution> builder)
    {
        builder.ToTable("work_contributions");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.RootId).HasColumnName("root_id").HasConversion(id => id.Value, v => new WorkItemId(v));
        builder.Property(x => x.ChildId).HasColumnName("child_id").HasConversion(id => id.Value, v => new WorkItemId(v));
        builder.Property(x => x.Ordinal).HasColumnName("ordinal");
        builder.Property(x => x.Agent).HasColumnName("agent").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Part).HasColumnName("part").HasMaxLength(48).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(x => x.ChildId).IsUnique().HasDatabaseName("ux_work_contributions_child_id");
        builder.HasIndex(x => new { x.RootId, x.Ordinal }).IsUnique().HasDatabaseName("ux_work_contributions_root_id_ordinal");
        builder.HasOne<WorkItem>().WithMany().HasForeignKey(x => x.RootId).OnDelete(DeleteBehavior.Cascade);
        builder.HasOne<WorkItem>().WithMany().HasForeignKey(x => x.ChildId).OnDelete(DeleteBehavior.Cascade);
    }
}
