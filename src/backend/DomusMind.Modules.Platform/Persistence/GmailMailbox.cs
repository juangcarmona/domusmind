using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class GmailMailbox
{
    public Guid Id { get; set; }
    public Guid HouseholdId { get; set; }
    public Guid MemberId { get; set; }
    public Guid OwnerAccountId { get; set; }
    public string GoogleSubject { get; set; } = "";
    public string Address { get; set; } = "";
    public string ProtectedRefreshToken { get; set; } = "";
    public Guid Revision { get; set; }
}

internal sealed class GmailMailboxConfiguration : IEntityTypeConfiguration<GmailMailbox>
{
    public void Configure(EntityTypeBuilder<GmailMailbox> row)
    {
        row.ToTable("gmail_mailboxes");
        row.HasKey(value => value.Id);
        row.Property(value => value.GoogleSubject).HasMaxLength(200);
        row.Property(value => value.Address).HasMaxLength(256);
        row.Property(value => value.Revision).IsConcurrencyToken();
        row.HasIndex(value => new { value.HouseholdId, value.MemberId, value.OwnerAccountId });
        row.HasIndex(value => value.GoogleSubject).IsUnique().HasDatabaseName("ux_gmail_mailbox_google_subject");
    }
}
