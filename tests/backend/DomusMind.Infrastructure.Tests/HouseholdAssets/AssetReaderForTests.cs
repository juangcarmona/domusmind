using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.HouseholdAssets.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.HouseholdAssets;

internal static class AssetReaderForTests
{
    internal static AssetReader Create(DomusMindDbContext core) => new(
        new HouseholdAssetsDbContext(new DbContextOptionsBuilder<HouseholdAssetsDbContext>()
            .UseNpgsql(core.Database.GetDbConnection()).Options));
}
