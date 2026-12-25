using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Api.Tests.Lists;

public sealed class TemporalListReaderPostgreSqlTests
{
    [Fact]
    public async Task Maps_only_temporal_items_for_the_requested_family()
    {
        var admin = await Languages.PostgreSqlServer.AdminConnectionStringAsync();
        await using var testDatabase = await MigratedTestDatabase.CreateAsync(admin);
        await using var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseNpgsql(testDatabase.ConnectionString).Options);
        var family = FamilyId.New();
        var list = SharedList.Create(ListId.New(), family, ListName.Create("Synthetic supplies"),
            ListKind.Create("shopping"), null, null, null, DateTime.UtcNow);
        var dated = list.AddItem(ListItemId.New(), ListItemName.Create("Dated item"), null, null,
            DateTime.UtcNow);
        list.SetItemTemporal(dated.Id, new DateOnly(2026, 12, 25), null, null, DateTime.UtcNow);
        list.AddItem(ListItemId.New(), ListItemName.Create("Undated item"), null, null, DateTime.UtcNow);
        db.Lists.Add(list);
        await db.SaveChangesAsync();

        var reader = new TemporalListReader(db);
        var rows = await reader.ReadAsync(family.Value, CancellationToken.None);
        Assert.Equal(dated.Id.Value, Assert.Single(rows).ItemId);
        Assert.Empty(await reader.ReadAsync(FamilyId.New().Value, CancellationToken.None));
    }
}
