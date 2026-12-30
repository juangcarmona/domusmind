using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Platform.Persistence;

internal sealed class PersonalAgentDraft
{
    public Guid Id { get; init; }
    public Guid HouseholdId { get; init; }
    public Guid MemberId { get; init; }
    public Guid OwnerAccountId { get; init; }
    public bool DisclosedChildDraft { get; init; }
    public required string Name { get; set; }
    public required string Purpose { get; set; }
    public string? AgentType { get; set; }
    public string? Portrait { get; set; }
    public Guid Revision { get; set; }
    public Guid? ActiveRevision { get; set; }
    public bool Paused { get; set; }
    public Guid? ExecutionAuthorizationId { get; set; }
}

internal sealed class PersonalAgentDraftConfiguration : IEntityTypeConfiguration<PersonalAgentDraft>
{
    public void Configure(EntityTypeBuilder<PersonalAgentDraft> row)
    {
        row.ToTable("personal_agent_drafts");
        row.HasKey(draft => draft.Id);
        row.Property(draft => draft.Name).HasMaxLength(80);
        row.Property(draft => draft.Purpose).HasMaxLength(1000);
        row.Property(draft => draft.AgentType).HasMaxLength(20);
        row.Property(draft => draft.Portrait).HasMaxLength(12);
        row.Property(draft => draft.Revision).IsConcurrencyToken();
        row.HasIndex(draft => new { draft.HouseholdId, draft.OwnerAccountId });
    }
}
