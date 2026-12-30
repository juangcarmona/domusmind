using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class GmailConsent
{
    public string StateHash { get; set; } = "";
    public Guid HouseholdId { get; set; }
    public Guid MemberId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string RedirectUri { get; set; } = "";
    public string ProtectedVerifier { get; set; } = "";
    public DateTimeOffset ExpiresAt { get; set; }
}

internal sealed class GmailConsentConfiguration : IEntityTypeConfiguration<GmailConsent>
{
    public void Configure(EntityTypeBuilder<GmailConsent> row)
    {
        row.ToTable("gmail_consents");
        row.HasKey(value => value.StateHash);
        row.Property(value => value.StateHash).HasMaxLength(64);
        row.Property(value => value.RedirectUri).HasMaxLength(2048);
        row.HasIndex(value => value.ExpiresAt);
    }
}
