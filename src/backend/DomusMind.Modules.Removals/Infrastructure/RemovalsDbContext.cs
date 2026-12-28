using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.Removals.Infrastructure;

/// <summary>The Removals module DbContext (ADR-0023). It maps only the schema "removals" in the ledger database.</summary>
internal sealed class RemovalsDbContext(DbContextOptions<RemovalsDbContext> options) : DbContext(options)
{
    public const string Schema = "removals";

    public DbSet<RemovalRecordEntity> Records => Set<RemovalRecordEntity>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(RemovalsDbContext).Assembly);
    }
}
