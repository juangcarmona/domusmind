using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Knowledge.RememberedFacts;

/// <summary>A private remembered fact about what a member calls a device. Holds no observation or permission.</summary>
internal sealed class RememberedHomeReference
{
    internal const string RemovalKind = "knowledge-home-reference";

    public Guid Id { get; init; }
    public Guid FamilyId { get; init; }
    public Guid AccountId { get; init; }
    public string Kind { get; init; } = null!;
    public Guid ConnectionId { get; init; }
    public string EntityId { get; init; } = null!;
    public DateTimeOffset ConfirmedAt { get; init; }
}

internal sealed class RememberedHomeReferenceConfiguration : IEntityTypeConfiguration<RememberedHomeReference>
{
    public void Configure(EntityTypeBuilder<RememberedHomeReference> builder)
    {
        builder.ToTable("remembered_home_references");
        builder.HasKey(fact => fact.Id);
        builder.HasIndex(fact => new { fact.FamilyId, fact.AccountId, fact.Kind }).IsUnique();
        builder.Property(fact => fact.Kind).HasMaxLength(100).IsRequired();
        builder.Property(fact => fact.EntityId).HasMaxLength(255).IsRequired();
    }
}
