using DomusMind.Modules.Operation.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace DomusMind.Modules.Operation.Persistence;

internal sealed class HomeAssistantConnectionConfiguration : IEntityTypeConfiguration<HomeAssistantConnection>
{
    public void Configure(EntityTypeBuilder<HomeAssistantConnection> builder)
    {
        builder.ToTable("home_assistant_connections", OperationDbContext.Schema);
        builder.HasKey(x => x.Id);
        builder.Ignore(x => x.Coverage);
        builder.Property(x => x.Name).HasMaxLength(200).IsRequired();
        builder.Property(x => x.OpenedDisclosureRevision).HasMaxLength(32);
        builder.Property(x => x.Revision).IsConcurrencyToken();
        builder.HasIndex(x => x.HomeId);
        builder.HasIndex(x => x.OpenedFamilyId);
        builder.HasIndex(x => x.AssignedFamilyId);
        builder.HasMany(x => x.Entities).WithOne().HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Entities).UsePropertyAccessMode(PropertyAccessMode.Field);
        builder.HasMany(x => x.Operations).WithOne().HasForeignKey(x => x.ConnectionId).OnDelete(DeleteBehavior.Cascade);
        builder.Navigation(x => x.Operations).UsePropertyAccessMode(PropertyAccessMode.Field);
    }
}

internal sealed class HomeAssistantOperationConfiguration : IEntityTypeConfiguration<HomeAssistantOperation>
{
    public void Configure(EntityTypeBuilder<HomeAssistantOperation> builder)
    {
        builder.ToTable("home_assistant_operations", OperationDbContext.Schema);
        builder.HasKey(x => new { x.ConnectionId, x.Key });
        builder.Property(x => x.Key).HasMaxLength(100);
        builder.Property(x => x.ObservedDefinitionHash).HasMaxLength(128);
        builder.Property(x => x.ReviewedDefinitionHash).HasMaxLength(128);
    }
}

internal sealed class HomeAssistantEntityConfiguration : IEntityTypeConfiguration<HomeAssistantEntity>
{
    public void Configure(EntityTypeBuilder<HomeAssistantEntity> builder)
    {
        builder.ToTable("home_assistant_entities", OperationDbContext.Schema);
        builder.HasKey(x => new { x.ConnectionId, x.EntityId });
        builder.Property(x => x.EntityId).HasMaxLength(255);
        builder.Property(x => x.Room).HasMaxLength(200);
        builder.Property(x => x.Kind).HasMaxLength(100);
    }
}
