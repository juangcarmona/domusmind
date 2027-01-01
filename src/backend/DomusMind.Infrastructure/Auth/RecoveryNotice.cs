using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Auth;

internal sealed class RecoveryNotice
{
    public Guid Id { get; init; }
    public Guid RecipientId { get; init; }
    public Guid FamilyId { get; init; }
    public Guid MemberId { get; init; }
    public DateTime SentAtUtc { get; init; }
}

internal sealed class RecoveryNoticeConfiguration : IEntityTypeConfiguration<RecoveryNotice>
{
    public void Configure(EntityTypeBuilder<RecoveryNotice> builder)
    {
        builder.ToTable("recovery_notices");
        builder.HasKey(n => n.Id);
        builder.HasIndex(n => n.RecipientId);
    }
}
