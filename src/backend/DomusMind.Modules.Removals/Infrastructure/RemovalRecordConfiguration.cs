using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Removals.Infrastructure;

internal sealed class RemovalRecordConfiguration : IEntityTypeConfiguration<RemovalRecordEntity>
{
    public const int KindLength = 64;
    public const int IdLength = 128;
    public const int ReasonLength = 32;

    public void Configure(EntityTypeBuilder<RemovalRecordEntity> builder)
    {
        builder.ToTable("records", t =>
            t.HasCheckConstraint("ck_records_reason_kind", "reason_kind IN ('deleted','restricted','withdrawn','expired','revoked')"));
        builder.HasKey(x => x.Sequence);
        builder.Property(x => x.Sequence).HasColumnName("sequence").UseIdentityAlwaysColumn();
        builder.Property(x => x.SourceKind).HasColumnName("source_kind").HasMaxLength(KindLength).IsRequired();
        builder.Property(x => x.SourceId).HasColumnName("source_id").HasMaxLength(IdLength).IsRequired();
        builder.Property(x => x.ReasonKind).HasColumnName("reason_kind").HasMaxLength(ReasonLength).IsRequired();
        builder.Property(x => x.RemovedAt).HasColumnName("removed_at");
        builder.Property(x => x.Retired).HasColumnName("retired");
        builder.HasIndex(x => new { x.SourceKind, x.SourceId }).HasDatabaseName("ix_records_source");
    }
}
