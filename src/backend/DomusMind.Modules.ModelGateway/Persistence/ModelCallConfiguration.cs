using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.ModelGateway.Persistence;

internal sealed class ModelCallConfiguration : IEntityTypeConfiguration<ModelCall>
{
    public void Configure(EntityTypeBuilder<ModelCall> builder)
    {
        builder.ToTable("model_calls", t =>
            t.HasCheckConstraint("ck_model_calls_status", "status IN ('ok','model_unavailable','no_allowed_endpoint','budget_exhausted','cancelled')"));
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(x => x.ItemId).HasColumnName("item_id");
        builder.Property(x => x.Generation).HasColumnName("generation").HasDefaultValue(0);
        builder.Property(x => x.EndpointName).HasColumnName("endpoint_name").HasMaxLength(128);
        builder.Property(x => x.EndpointKind).HasColumnName("endpoint_kind").HasMaxLength(16);
        builder.Property(x => x.IsStub).HasColumnName("is_stub").HasDefaultValue(false);
        builder.Property(x => x.Model).HasColumnName("model").HasMaxLength(200).IsRequired();
        builder.Property(x => x.Status).HasColumnName("status").HasMaxLength(32).IsRequired();
        builder.Property(x => x.UpstreamStatus).HasColumnName("upstream_status");
        builder.Property(x => x.DurationMs).HasColumnName("duration_ms");
        builder.Property(x => x.PromptTokens).HasColumnName("prompt_tokens");
        builder.Property(x => x.CompletionTokens).HasColumnName("completion_tokens");
        builder.Property(x => x.CreatedAt).HasColumnName("created_at");
        builder.HasIndex(x => x.ItemId).HasDatabaseName("ix_model_calls_item_id");
        builder.HasIndex(x => x.CreatedAt).HasDatabaseName("ix_model_calls_created_at");
    }
}
