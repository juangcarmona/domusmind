using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.ValueObjects;
using DomusMind.Domain.Shared;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Xunit;

namespace DomusMind.Infrastructure.Tests.Responsibilities;

public sealed class ResponsibilitiesMigrationPostgreSqlTests
{
    [AssetPostgreSqlFact]
    public async Task Up_and_Down_move_the_table_between_schemas_and_keep_every_row()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            await using var areas = fixture.CreateResponsibilitiesContext();
            var secondary = ResponsibilityDomain.Create(ResponsibilityDomainId.New(), fixture.FamilyId,
                ResponsibilityAreaName.Create("Synthetic garden"), HexColor.From("#22C55E"), DateTime.UtcNow);
            secondary.AssignPrimaryOwner(fixture.MemberId);
            secondary.AssignSecondaryOwner(fixture.ForeignMemberId);
            secondary.Archive();
            areas.Areas.Add(secondary);
            await areas.SaveChangesAsync();
            var before = await Snapshot(core, "responsibilities");
            Assert.Equal(3, before.Count);

            var migrator = areas.GetService<IMigrator>();
            await migrator.MigrateAsync("0");
            Assert.Equal(before, await Snapshot(core, "public"));
            Assert.Equal(0, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM information_schema.tables WHERE table_schema = 'responsibilities' AND table_name = 'responsibility_domains'").SingleAsync());

            await migrator.MigrateAsync();
            Assert.Equal(before, await Snapshot(core, "responsibilities"));
            var reloaded = await areas.Areas.AsNoTracking().SingleAsync(x => x.Id == secondary.Id);
            Assert.True(reloaded.IsArchived);
            Assert.Equal(fixture.MemberId, reloaded.PrimaryOwnerId);
            Assert.Equal(fixture.ForeignMemberId, Assert.Single(reloaded.SecondaryOwnerIds));
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [AssetPostgreSqlFact]
    public async Task The_moved_table_has_no_foreign_keys_to_or_from_other_tables()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            Assert.Equal(0, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM pg_constraint WHERE contype = 'f' AND (conrelid = 'responsibilities.responsibility_domains'::regclass OR confrelid = 'responsibilities.responsibility_domains'::regclass)").SingleAsync());
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    [AssetPostgreSqlFact]
    public async Task The_core_migration_does_not_drop_the_moved_table()
    {
        var fixture = new AssetPostgreSqlFixture();
        await fixture.InitializeAsync();
        try
        {
            await using var core = fixture.CreateContext();
            var migrator = core.GetService<IMigrator>();
            var move = Assert.Single(core.Database.GetMigrations(), name => name.EndsWith("_MoveResponsibilitiesToModule"));
            var previous = core.Database.GetMigrations().TakeWhile(name => name != move).Last();
            await using var areas = fixture.CreateResponsibilitiesContext();
            await areas.GetService<IMigrator>().MigrateAsync("0");
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM public.responsibility_domains WHERE id = {0}", fixture.AreaId.Value).SingleAsync());
            await migrator.MigrateAsync(previous);
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM public.responsibility_domains WHERE id = {0}", fixture.AreaId.Value).SingleAsync());
            await migrator.MigrateAsync(move);
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM public.responsibility_domains WHERE id = {0}", fixture.AreaId.Value).SingleAsync());
            await areas.GetService<IMigrator>().MigrateAsync();
            Assert.Equal(1, await core.Database.SqlQueryRaw<int>(
                "SELECT count(*)::integer AS \"Value\" FROM responsibilities.responsibility_domains WHERE id = {0}", fixture.AreaId.Value).SingleAsync());
        }
        finally
        {
            await fixture.DisposeAsync();
        }
    }

    private const string Columns = "concat_ws('|', id, family_id, name, color, primary_owner_id, created_at_utc, is_archived, secondary_owner_ids) AS \"Value\"";

    private static async Task<List<string>> Snapshot(DomusMind.Infrastructure.Persistence.DomusMindDbContext core, string schema)
        => schema == "public"
            ? await core.Database.SqlQueryRaw<string>("SELECT " + Columns + " FROM public.responsibility_domains ORDER BY id").ToListAsync()
            : await core.Database.SqlQueryRaw<string>("SELECT " + Columns + " FROM responsibilities.responsibility_domains ORDER BY id").ToListAsync();
}
