using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class OperatorNoticeConfiguration : IEntityTypeConfiguration<OperatorNotice>
{
    public void Configure(EntityTypeBuilder<OperatorNotice> builder)
    {
        builder.ToTable("operator_notices", t =>
        {
            t.HasCheckConstraint("ck_operator_notices_kind", "kind IN ('skill_waiting','skill_auto_activated','skill_rolled_back','skill_unverified','skill_post_check_unverified')");
            t.HasCheckConstraint("ck_operator_notices_audience", "audience IN ('family','operator')");
            t.HasCheckConstraint("ck_operator_notices_reach", "reach IN ('Small','Wide')");
            t.HasCheckConstraint("ck_operator_notices_sha256", "length(sha256) = 64");
        });
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.Kind).HasColumnName("kind").HasMaxLength(32).IsRequired();
        builder.Property(x => x.Skill).HasColumnName("skill").HasMaxLength(64).IsRequired();
        builder.Property(x => x.VersionId).HasColumnName("version_id");
        builder.Property(x => x.Sha256).HasColumnName("sha256").HasMaxLength(64).IsRequired();
        builder.Property(x => x.Audience).HasColumnName("audience").HasMaxLength(16).IsRequired();
        builder.Property(x => x.Reach).HasColumnName("reach").HasMaxLength(8).IsRequired();
        builder.Property(x => x.Reasons).HasColumnName("reasons").HasMaxLength(2048).IsRequired();
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(x => new { x.Kind, x.VersionId, x.Sha256 }).IsUnique().HasDatabaseName("ux_operator_notices_kind_version_sha256");
        builder.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_operator_notices_created_at");
    }
}

internal sealed class PlatformSettingConfiguration : IEntityTypeConfiguration<PlatformSetting>
{
    public void Configure(EntityTypeBuilder<PlatformSetting> builder)
    {
        builder.ToTable("settings");
        builder.HasKey(x => x.Key);
        builder.Property(x => x.Key).HasColumnName("key").HasMaxLength(64);
        builder.Property(x => x.Value).HasColumnName("value").HasMaxLength(256).IsRequired();
        builder.Property(x => x.UpdatedAt).HasColumnName("updated_at");
        builder.Property(x => x.UpdatedBy).HasColumnName("updated_by");
    }
}
