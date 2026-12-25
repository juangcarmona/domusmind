using DomusMind.Domain.HouseholdAssets;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Infrastructure.Tests.HouseholdAssets;

public sealed class HouseholdAssetsMigrationPostgreSqlTests
{
    [AssetPostgreSqlFact]
    public async Task UpAndDownPreserveAssetLocationAndForeignKey()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            await using var assets = fixture.CreateModuleContext(core);
            var location = AssetLocation.Create(AssetLocationId.New(), fixture.FamilyId, "Synthetic location");
            var asset = Asset.Create(AssetId.New(), fixture.FamilyId, "Synthetic asset", "Other");
            asset.Update("Synthetic asset", "Other", null, null, null, null, null, location.Id, null, null);
            assets.Set<AssetLocation>().Add(location);
            assets.Set<Asset>().Add(asset);
            await assets.SaveChangesAsync();

            var migrator = assets.GetService<IMigrator>();
            await migrator.MigrateAsync("0");
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM public.household_assets WHERE id = {0}", asset.Id.Value).SingleAsync());
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM public.household_asset_locations WHERE id = {0}", location.Id.Value).SingleAsync());

            await migrator.MigrateAsync();
            Assert.Equal(location.Id, (await assets.Set<Asset>().AsNoTracking()
                .SingleAsync(item => item.Id == asset.Id)).LocationId);
            Assert.Equal(2, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM pg_constraint WHERE conrelid = 'householdassets.household_assets'::regclass AND contype = 'f'").SingleAsync());
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }
}
