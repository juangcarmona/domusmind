using DomusMind.Infrastructure.Auth;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Infrastructure.Persistence.Configurations.Auth;

public sealed class ExternalAccessInvitationConfiguration : IEntityTypeConfiguration<ExternalAccessInvitation>
{
    public void Configure(EntityTypeBuilder<ExternalAccessInvitation> builder)
    {
        builder.ToTable("external_access_invitations");
        builder.HasKey(x => x.UserId);
        builder.Property(x => x.Email).HasMaxLength(256).IsRequired();
        builder.Property(x => x.TokenHash).HasMaxLength(64).IsConcurrencyToken().IsRequired();
        builder.HasIndex(x => x.TokenHash).IsUnique();
        builder.HasOne<AuthUser>().WithMany().HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Cascade);
    }
}
