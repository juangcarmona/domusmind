using DomusMind.Domain.Family;
using FamilyAggregate = DomusMind.Domain.Family.Family;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Family.Persistence;

internal sealed class FamilyDbContext(DbContextOptions<FamilyDbContext> options) : DbContext(options)
{
    public const string Schema = "family";

    public DbSet<FamilyAggregate> Families => Set<FamilyAggregate>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(FamilyDbContext).Assembly);
    }
}
