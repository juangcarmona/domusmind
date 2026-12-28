using DomusMind.Domain.Documents;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Documents.Persistence;

internal sealed class DocumentPersistence : IEntityTypeConfiguration<HouseholdDocument>
{
    public void Configure(EntityTypeBuilder<HouseholdDocument> builder)
    {
        builder.ToTable("household_documents");
        builder.HasKey(x => x.Id);
        builder.Property(x => x.Id).HasColumnName("id").HasConversion(id => id.Value, id => new DocumentId(id))
            .ValueGeneratedNever();
        builder.Property(x => x.FamilyId).HasColumnName("family_id").HasConversion(id => id.Value, id => new FamilyId(id));
        builder.Property(x => x.OwnerId).HasColumnName("owner_id").HasConversion(id => id.Value, id => new MemberId(id));
        builder.Property(x => x.Title).HasColumnName("title").HasMaxLength(160);
        builder.Property(x => x.Provenance).HasColumnName("provenance").HasMaxLength(300);
        builder.Property(x => x.AssetId).HasColumnName("asset_id");
        builder.Property(x => x.ExternalUrl).HasColumnName("external_url").HasMaxLength(2048);
        builder.Property(x => x.CreationRequestId).HasColumnName("creation_request_id");
        builder.Property(x => x.TelegramPairingId).HasColumnName("telegram_pairing_id");
        builder.Property(x => x.TelegramPairingGeneration).HasColumnName("telegram_pairing_generation");
        builder.Property(x => x.TelegramShareFileRevisionId).HasColumnName("telegram_share_file_revision_id");
        builder.Property(x => x.TelegramGroupSearchAllowed).HasColumnName("telegram_group_search_allowed");
        builder.Property(x => x.IsFamilyDocument).HasColumnName("is_family_document");
        builder.Property(x => x.ShareWithWholeFamily).HasColumnName("share_with_whole_family");
        builder.Property(x => x.DeletedAtUtc).HasColumnName("deleted_at_utc");
        builder.Property(x => x.Version).HasColumnName("version").IsConcurrencyToken();
        builder.Property(x => x.UpdatedAtUtc).HasColumnName("updated_at_utc");
        builder.HasIndex(x => new { x.FamilyId, x.UpdatedAtUtc });
        builder.HasIndex(x => new { x.FamilyId, x.AssetId });
        builder.HasIndex(x => new { x.FamilyId, x.OwnerId, x.CreationRequestId }).IsUnique();
        builder.Ignore(x => x.DomainEvents);
        builder.Ignore(x => x.AggregateId);

        builder.OwnsMany(x => x.Grants, grant =>
        {
            grant.ToTable("household_document_grants");
            grant.WithOwner().HasForeignKey("DocumentId");
            grant.Property<DocumentId>("DocumentId").HasColumnName("document_id");
            grant.Property(x => x.MemberId).HasColumnName("member_id")
                .HasConversion(id => id.Value, id => new MemberId(id));
            grant.HasKey("DocumentId", nameof(DocumentGrant.MemberId));
            grant.HasIndex(x => x.MemberId);
        });

        builder.OwnsMany(x => x.Revisions, revision =>
        {
            revision.ToTable("household_document_revisions");
            revision.WithOwner().HasForeignKey("DocumentId");
            revision.Property<DocumentId>("DocumentId").HasColumnName("document_id");
            revision.HasKey(x => x.Id);
            revision.Property(x => x.Id).HasColumnName("id").ValueGeneratedNever();
            revision.Property(x => x.RequestId).HasColumnName("request_id");
            revision.Property(x => x.Number).HasColumnName("number");
            revision.Property(x => x.Digest).HasColumnName("digest").HasMaxLength(64);
            revision.Property(x => x.Length).HasColumnName("length");
            revision.Property(x => x.CreatedAtUtc).HasColumnName("created_at_utc");
            revision.HasIndex("DocumentId", nameof(DocumentRevision.Number)).IsUnique();
            revision.HasIndex("DocumentId", nameof(DocumentRevision.RequestId)).IsUnique();
        });

        builder.Navigation(x => x.Grants).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.Navigation(x => x.Revisions).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}
