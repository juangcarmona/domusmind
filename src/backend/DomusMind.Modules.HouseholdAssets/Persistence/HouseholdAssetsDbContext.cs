using DomusMind.Domain.HouseholdAssets;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Modules.HouseholdAssets.Persistence;

public sealed class HouseholdAssetsDbContext(DbContextOptions<HouseholdAssetsDbContext> options) : DbContext(options)
{
    public const string Schema = "householdassets";

    internal DbSet<Asset> Assets => Set<Asset>();
    internal DbSet<AssetLocation> Locations => Set<AssetLocation>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.HasDefaultSchema(Schema);
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(HouseholdAssetsDbContext).Assembly);
    }
}
