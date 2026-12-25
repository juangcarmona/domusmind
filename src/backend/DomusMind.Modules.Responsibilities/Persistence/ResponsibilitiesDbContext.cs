using DomusMind.Domain.Responsibilities;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Responsibilities.Persistence;

internal sealed class ResponsibilitiesDbContext(DbContextOptions<ResponsibilitiesDbContext> options) : DbContext(options)
{
    public const string Schema = "responsibilities";

    public DbSet<ResponsibilityDomain> Areas => Set<ResponsibilityDomain>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(ResponsibilitiesDbContext).Assembly);
    }
}
