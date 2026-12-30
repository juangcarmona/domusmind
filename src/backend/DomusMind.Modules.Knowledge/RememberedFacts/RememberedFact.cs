using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Knowledge.RememberedFacts;

/// <summary>An accepted fact. Proposed statements and outstanding consents never enter this table.</summary>
internal sealed class RememberedFact
{
    public Guid Id { get; init; }
    public Guid FamilyId { get; init; }
    public Guid SpeakerAccountId { get; init; }
    public Guid? SubjectMemberId { get; init; }
    public string Audience { get; init; } = null!;
    public string Topic { get; init; } = null!;
    public string Statement { get; init; } = null!;
    public DateTimeOffset ConfirmedAt { get; init; }
    public DateTimeOffset? ExpiresAt { get; init; }
    public bool RequiresConsent { get; init; }
    public Guid? ApprovedByAccountId { get; init; }

    internal const string RemovalKind = "knowledge-remembered-fact";
}

internal sealed class RememberedFactConfiguration : IEntityTypeConfiguration<RememberedFact>
{
    public void Configure(EntityTypeBuilder<RememberedFact> builder)
    {
        builder.ToTable("remembered_facts", table =>
        {
            table.HasCheckConstraint("ck_remembered_fact_audience", "audience IN ('family', 'personal')");
            table.HasCheckConstraint("ck_remembered_fact_consent",
                "NOT requires_consent OR (subject_member_id IS NOT NULL AND approved_by_account_id IS NOT NULL)");
        });
        builder.HasKey(fact => fact.Id);
        builder.HasIndex(fact => new { fact.FamilyId, fact.Audience, fact.Topic });
        builder.Property(fact => fact.Id).HasColumnName("id").ValueGeneratedNever();
        builder.Property(fact => fact.FamilyId).HasColumnName("family_id");
        builder.Property(fact => fact.SpeakerAccountId).HasColumnName("speaker_account_id");
        builder.Property(fact => fact.SubjectMemberId).HasColumnName("subject_member_id");
        builder.Property(fact => fact.Audience).HasColumnName("audience").HasMaxLength(16);
        builder.Property(fact => fact.Topic).HasColumnName("topic").HasMaxLength(160);
        builder.Property(fact => fact.Statement).HasColumnName("statement").HasMaxLength(500);
        builder.Property(fact => fact.ConfirmedAt).HasColumnName("confirmed_at");
        builder.Property(fact => fact.ExpiresAt).HasColumnName("expires_at");
        builder.Property(fact => fact.RequiresConsent).HasColumnName("requires_consent");
        builder.Property(fact => fact.ApprovedByAccountId).HasColumnName("approved_by_account_id");
    }
}
