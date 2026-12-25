using DomusMind.Modules.HouseholdAssets;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Abstractions;
using DomusMind.Contracts.HouseholdAssets;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Infrastructure.Auth;
using DomusMind.Modules.HouseholdAssets.Persistence;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Responsibilities.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Npgsql;

namespace DomusMind.Infrastructure.Tests.HouseholdAssets;

public sealed class AssetPersistenceTests(AssetPostgreSqlFixture fixture) : IClassFixture<AssetPostgreSqlFixture>
{
    private AssetReferenceReader References(DomusMindDbContext db)
        => new(new DomusMind.Modules.Family.HouseholdReader(db.FamilyContext), new ResponsibilityAreaReader(fixture.CreateResponsibilitiesContext()));

    [AssetPostgreSqlFact]
    public async Task FailedEventDispatchRollsBackAssetAndEventLogTogether()
    {
        int eventCount;
        await using (var core = fixture.CreateContext())
        await using (var assets = fixture.CreateModuleContext(core))
        {
            eventCount = await core.EventLog.CountAsync();
            var handler = new RegisterAsset.RegisterAssetCommandHandler(assets,
                new FamilyAuthorizationService(core), References(core),
                new AssetMutationLock(assets, core), new EventLogWriter(core, new FailingDispatcher(), assets: assets));
            await Assert.ThrowsAsync<InvalidOperationException>(() => handler.Handle(
                new RegisterAsset.RegisterAssetCommand(fixture.FamilyId.Value, fixture.UserId,
                    new AssetDetailsRequest("Synthetic rollback asset", "Other")), default));
        }
        await using var verify = fixture.CreateContext();
        await using var verifyAssets = fixture.CreateModuleContext(verify);
        Assert.False(await verifyAssets.Set<Asset>().AnyAsync(asset => asset.Name == "Synthetic rollback asset"));
        Assert.Equal(eventCount, await verify.EventLog.CountAsync());
    }

    private sealed class FailingDispatcher : IDomainEventDispatcher
    {
        public Task Dispatch(IReadOnlyCollection<IDomainEvent> domainEvents, CancellationToken cancellationToken = default)
            => throw new InvalidOperationException("Synthetic event dispatch failure");
    }

    [AssetPostgreSqlFact]
    public async Task ArchiveRestoreRoundTripPreservesReferencesHistoryAndOtherAssets()
    {
        var parent = AssetId.New();
        var id = AssetId.New();
        var location = AssetLocationId.New();
        await using (var db = fixture.CreateContext())
        {
            await using var dbAssets = fixture.CreateModuleContext(db);
            var parentAsset = Asset.Create(parent, fixture.FamilyId, "House", "Property");
            var asset = Asset.Create(id, fixture.FamilyId, "Boiler", "Appliance");
            asset.Update("Boiler", "Appliance", "Acme", "One", "S123", "Managed", parent, location, fixture.MemberId, fixture.AreaId);
            dbAssets.Set<AssetLocation>().Add(AssetLocation.Create(location, fixture.FamilyId, "Home"));
            dbAssets.Set<Asset>().AddRange(parentAsset, asset);
            await new EventLogWriter(db, null, assets: dbAssets).WriteAsync([parentAsset, asset]);
        }
        AssetResponse before;
        Dictionary<Guid, string> history;
        await using (var db = fixture.CreateContext())
        {
            await using var dbAssets = fixture.CreateModuleContext(db);
            before = await new GetAsset.GetAssetQueryHandler(dbAssets, new FamilyAuthorizationService(db))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
            history = await db.EventLog.Where(x => x.AggregateId == id.Value.ToString("D"))
                .ToDictionaryAsync(x => x.EventId, x => x.PayloadJson);
            Assert.NotEmpty(history);
            await new ArchiveAsset.ArchiveAssetCommandHandler(dbAssets, new FamilyAuthorizationService(db), new AssetMutationLock(dbAssets, db), new EventLogWriter(db, null, assets: dbAssets))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
        }
        await using (var db = fixture.CreateContext())
        {
            await using var dbAssets = fixture.CreateModuleContext(db);
            var archived = await new GetAsset.GetAssetQueryHandler(dbAssets, new FamilyAuthorizationService(db))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
            Assert.Equal(before with { Status = "Archived", Revision = before.Revision + 1 }, archived);
            Assert.False((await dbAssets.Set<Asset>().SingleAsync(x => x.Id == parent)).IsArchived);
            Assert.Null((await dbAssets.Set<AssetLocation>().SingleAsync(x => x.Id == location)).Address);
            var error = await Assert.ThrowsAsync<AssetsException>(() => new UpdateAsset.UpdateAssetCommandHandler(dbAssets,
                new FamilyAuthorizationService(db), References(db), new AssetMutationLock(dbAssets, db), new EventLogWriter(db, null, assets: dbAssets))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId, new("Changed", "Other")), default));
            Assert.Equal(AssetsErrorCode.Conflict, error.Code);
            await new RestoreAsset.RestoreAssetCommandHandler(dbAssets, new FamilyAuthorizationService(db), new AssetMutationLock(dbAssets, db), new EventLogWriter(db, null, assets: dbAssets))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
        }
        await using (var db = fixture.CreateContext())
        {
            await using var dbAssets = fixture.CreateModuleContext(db);
            var restored = await new GetAsset.GetAssetQueryHandler(dbAssets, new FamilyAuthorizationService(db))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
            Assert.Equal(before with { Revision = before.Revision + 2 }, restored);
            foreach (var entry in history)
                Assert.Equal(entry.Value, (await db.EventLog.SingleAsync(x => x.EventId == entry.Key)).PayloadJson);
            Assert.Equal(1, await db.EventLog.CountAsync(x => x.AggregateId == id.Value.ToString("D") && x.EventType == "AssetArchived"));
            Assert.Equal(1, await db.EventLog.CountAsync(x => x.AggregateId == id.Value.ToString("D") && x.EventType == "AssetRestored"));
        }
    }

    [AssetPostgreSqlFact]
    public async Task ConcurrentOppositeReparentingWaitsThenRejectsCycle()
    {
        var a = AssetId.New();
        var b = AssetId.New();
        await using (var setup = fixture.CreateContext())
        {
            await using var setupAssets = fixture.CreateModuleContext(setup);
            setupAssets.Set<Asset>().AddRange(Asset.Create(a, fixture.FamilyId, "A", "Other"), Asset.Create(b, fixture.FamilyId, "B", "Other"));
            await setupAssets.SaveChangesAsync();
        }
        await using var first = fixture.CreateContext();
        await using var firstAssets = fixture.CreateModuleContext(first);
        await using var second = fixture.CreateContext();
        await using var secondAssets = fixture.CreateModuleContext(second);
        await second.Database.OpenConnectionAsync();
        var secondPid = ((NpgsqlConnection)second.Database.GetDbConnection()).ProcessID;
        var heldLock = new HeldLock(new AssetMutationLock(firstAssets, first));
        var firstWrite = new UpdateAsset.UpdateAssetCommandHandler(firstAssets, new FamilyAuthorizationService(first), References(first), heldLock, new EventLogWriter(first, null, assets: firstAssets))
            .Handle(new(fixture.FamilyId.Value, a.Value, fixture.UserId, new("A", "Other", ParentAssetId: b.Value)), default);
        await heldLock.Acquired.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var secondWrite = new UpdateAsset.UpdateAssetCommandHandler(secondAssets, new FamilyAuthorizationService(second), References(second), new AssetMutationLock(secondAssets, second), new EventLogWriter(second, null, assets: secondAssets))
            .Handle(new(fixture.FamilyId.Value, b.Value, fixture.UserId, new("B", "Other", ParentAssetId: a.Value)), default);
        try
        {
            await using var observer = fixture.CreateContext();
        await using var observerAssets = fixture.CreateModuleContext(observer);
            var waiting = false;
            var deadline = DateTime.UtcNow.AddSeconds(10);
            while (!waiting && DateTime.UtcNow < deadline)
            {
                waiting = await observer.Database.SqlQuery<int>($"SELECT count(*)::integer AS \"Value\" FROM pg_locks WHERE pid = {secondPid} AND locktype = 'advisory' AND NOT granted").SingleAsync() > 0;
                if (!waiting) await Task.Delay(20);
            }
            Assert.True(waiting, "The competing writer must wait on the real PostgreSQL advisory lock.");
        }
        finally { heldLock.Release.TrySetResult(); }
        await firstWrite;
        var error = await Assert.ThrowsAsync<AssetsException>(() => secondWrite);
        Assert.Equal(AssetsErrorCode.InvalidInput, error.Code);
        await using var verification = fixture.CreateContext();
        await using var verificationAssets = fixture.CreateModuleContext(verification);
        Assert.Equal(b, (await verificationAssets.Set<Asset>().SingleAsync(x => x.Id == a)).ParentAssetId);
        Assert.Null((await verificationAssets.Set<Asset>().SingleAsync(x => x.Id == b)).ParentAssetId);
    }

    [AssetPostgreSqlFact]
    public async Task StaleTrackedEditCannotOverwriteArchive()
    {
        var id = AssetId.New();
        await using (var setup = fixture.CreateContext())
        {
            await using var setupAssets = fixture.CreateModuleContext(setup);
            setupAssets.Set<Asset>().Add(Asset.Create(id, fixture.FamilyId, "Tool", "Other"));
            await setupAssets.SaveChangesAsync();
        }
        await using var stale = fixture.CreateContext();
        await using var staleAssets = fixture.CreateModuleContext(stale);
        await staleAssets.Set<Asset>().SingleAsync(x => x.Id == id);
        await using (var current = fixture.CreateContext())
        {
            await using var currentAssets = fixture.CreateModuleContext(current);
            await new ArchiveAsset.ArchiveAssetCommandHandler(currentAssets, new FamilyAuthorizationService(current), new AssetMutationLock(currentAssets, current), new EventLogWriter(current, null, assets: currentAssets))
                .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId), default);
        }
        var error = await Assert.ThrowsAsync<AssetsException>(() => new UpdateAsset.UpdateAssetCommandHandler(staleAssets,
            new FamilyAuthorizationService(stale), References(stale), new AssetMutationLock(staleAssets, stale), new EventLogWriter(stale, null, assets: staleAssets))
            .Handle(new(fixture.FamilyId.Value, id.Value, fixture.UserId, new("Changed", "Other")), default));
        Assert.Equal(AssetsErrorCode.Conflict, error.Code);
        await using var verify = fixture.CreateContext();
        await using var verifyAssets = fixture.CreateModuleContext(verify);
        var saved = await verifyAssets.Set<Asset>().SingleAsync(x => x.Id == id);
        Assert.True(saved.IsArchived);
        Assert.Equal("Tool", saved.Name);
        Assert.False(await verify.EventLog.AnyAsync(x => x.AggregateId == id.Value.ToString("D") && x.EventType == "AssetUpdated"));
    }

    [AssetPostgreSqlFact]
    public async Task MigrationRollbackRequiresEmptyAssetTables()
    {
        var isolated = new AssetPostgreSqlFixture();
        const string mainMigration = "20261216004950_AddProductionExternalIdentity";
        try
        {
            await isolated.InitializeAtMigrationAsync(mainMigration);
            await using var db = isolated.CreateContext();
            var migrations = db.Database.GetMigrations().ToArray();
            var assetMigration = Assert.Single(migrations, name => name.EndsWith("_AddHouseholdAssetFoundation"));
            var previous = migrations[Array.IndexOf(migrations, assetMigration) - 1];
            Assert.Equal(mainMigration, (await db.Database.GetAppliedMigrationsAsync()).Last());
            var migrator = db.GetService<IMigrator>();
            await migrator.MigrateAsync(assetMigration);
            Assert.Equal(1, await db.Database.SqlQueryRaw<int>("SELECT count(*)::int AS \"Value\" FROM families WHERE id = {0}", isolated.FamilyId.Value).SingleAsync());
            var id = AssetId.New();
            var name = "Preserve this";
            var category = "Other";
            await db.Database.ExecuteSqlInterpolatedAsync($"INSERT INTO household_assets (id, family_id, name, category, is_archived, version) VALUES ({id.Value}, {isolated.FamilyId.Value}, {name}, {category}, false, 1)");
            var error = await Assert.ThrowsAsync<PostgresException>(() => migrator.MigrateAsync(previous));
            Assert.Equal("P0001", error.SqlState);
            Assert.Equal("Preserve this", await db.Database.SqlQueryRaw<string>("SELECT name AS \"Value\" FROM household_assets WHERE id = {0}", id.Value).SingleAsync());
            Assert.Equal(assetMigration, (await db.Database.GetAppliedMigrationsAsync()).Last());
        }
        finally { await isolated.DisposeAsync(); }
    }

    private sealed class HeldLock(IAssetMutationLock inner) : IAssetMutationLock
    {
        public TaskCompletionSource Acquired { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public TaskCompletionSource Release { get; } = new(TaskCreationOptions.RunContinuationsAsynchronously);
        public async Task<IAssetMutation> BeginAsync(Guid familyId, CancellationToken cancellationToken)
        {
            var mutation = await inner.BeginAsync(familyId, cancellationToken);
            Acquired.TrySetResult();
            await Release.Task.WaitAsync(TimeSpan.FromSeconds(15), cancellationToken);
            return mutation;
        }
    }
}
