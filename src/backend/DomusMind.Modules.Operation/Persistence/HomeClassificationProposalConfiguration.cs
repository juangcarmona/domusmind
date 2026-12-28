using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class HomeClassificationProposalConfiguration : IEntityTypeConfiguration<HomeClassificationProposal>
{
    public void Configure(EntityTypeBuilder<HomeClassificationProposal> builder)
    {
        builder.ToTable("home_classification_proposals", OperationDbContext.Schema);
        builder.HasKey(proposal => proposal.Id);
        builder.Property(proposal => proposal.Snapshot).HasColumnType("jsonb").IsRequired();
        builder.Property(proposal => proposal.AppliedAt).IsConcurrencyToken();
        builder.HasIndex(proposal => proposal.ExpiresAt);
    }
}
