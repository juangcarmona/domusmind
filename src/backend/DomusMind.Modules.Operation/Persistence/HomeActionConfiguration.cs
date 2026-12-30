using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class HomeActionRecordConfiguration : IEntityTypeConfiguration<HomeActionRecord>
{
    public void Configure(EntityTypeBuilder<HomeActionRecord> builder)
    {
        builder.ToTable("home_action_offers", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Code).HasMaxLength(16).IsRequired();
        builder.Property(x => x.Channel).HasMaxLength(20).IsRequired();
        builder.Property(x => x.EntityId).HasMaxLength(255).IsRequired();
        builder.Property(x => x.Verb).HasMaxLength(20).IsRequired();
        builder.Property(x => x.Description).HasMaxLength(400).IsRequired();
        builder.Property(x => x.State).HasMaxLength(20).IsRequired();
        builder.Property(x => x.ReportedValue).HasMaxLength(255);
        builder.Property(x => x.Batch).HasColumnType("jsonb");
        builder.Property(x => x.BatchOutcome).HasColumnType("jsonb");
        // The revision is the single-use claim: a second claimer of the same revision fails to save.
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => x.Code).IsUnique();
        builder.HasIndex(x => new { x.FamilyId, x.UserId, x.State });
    }
}
