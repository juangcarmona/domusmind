using Microsoft.EntityFrameworkCore;
namespace DomusMind.Modules.Setup.Persistence;
internal sealed class SetupDbContext(DbContextOptions<SetupDbContext> options) : DbContext(options)
{
    public DbSet<SystemInitializationRecord> SystemInitialization => Set<SystemInitializationRecord>();
    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema("setup");
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(SetupDbContext).Assembly);
    }
}
