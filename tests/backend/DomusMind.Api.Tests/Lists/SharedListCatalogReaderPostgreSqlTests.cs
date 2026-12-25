using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Lists;

public sealed class SharedListCatalogReaderPostgreSqlTests
{
    [Fact]
    public async Task Excludes_private_lists_from_catalog_and_grant_validation()
    {
        var admin = await Languages.PostgreSqlServer.AdminConnectionStringAsync();
        await using var testDatabase = await MigratedTestDatabase.CreateAsync(admin);
        await using var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseNpgsql(testDatabase.ConnectionString).Options);
        var family = FamilyId.New();
        var shared = NewList(family, "Shared synthetic list");
        var privateList = NewList(family, "Private synthetic list");
        db.Lists.AddRange(shared, privateList);
        db.Entry(privateList).Property(x => x.Visibility).CurrentValue = ListVisibility.Private;
        await db.SaveChangesAsync();

        var reader = new SharedListCatalogReader(db);
        var catalog = await reader.ReadVisibleActiveAsync(family.Value, 10, CancellationToken.None);
        Assert.Equal(shared.Id.Value, Assert.Single(catalog).Id);
        var allowed = await reader.FilterVisibleIdsAsync(family.Value,
            [shared.Id.Value, privateList.Id.Value], CancellationToken.None);
        Assert.Equal(shared.Id.Value, Assert.Single(allowed));

        shared.Archive(DateTime.UtcNow);
        await db.SaveChangesAsync();
        Assert.Empty(await reader.ReadVisibleActiveAsync(family.Value, 10, CancellationToken.None));
        Assert.Equal(shared.Id.Value, Assert.Single(await reader.FilterVisibleIdsAsync(family.Value,
            [shared.Id.Value], CancellationToken.None)));
    }

    private static SharedList NewList(FamilyId familyId, string name) => SharedList.Create(
        ListId.New(), familyId, ListName.Create(name), ListKind.Create("shopping"),
        null, null, null, DateTime.UtcNow);
}
