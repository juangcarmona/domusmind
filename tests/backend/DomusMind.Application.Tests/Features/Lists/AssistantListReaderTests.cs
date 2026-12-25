using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class AssistantListReaderTests
{
    [Fact]
    public async Task Reads_active_family_lists_and_checks_item_targets()
    {
        await using var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var family = FamilyId.New();
        var list = SharedList.Create(ListId.New(), family, ListName.Create("Synthetic supplies"),
            ListKind.Create("Shopping"), null, null, null, DateTime.UtcNow);
        var item = list.AddItem(ListItemId.New(), ListItemName.Create("Synthetic item"), "2", null,
            DateTime.UtcNow);
        db.Lists.Add(list);
        await db.SaveChangesAsync();

        var reader = new AssistantListReader(db);
        var rows = await reader.GetListsAsync(family.Value, CancellationToken.None);
        Assert.Single(rows);
        Assert.Equal(list.Id.Value, rows[0].listId);
        Assert.Equal(item.Id.Value, Assert.Single(rows[0].items).itemId);
        using var json = System.Text.Json.JsonDocument.Parse(System.Text.Json.JsonSerializer.Serialize(rows));
        Assert.Equal(["listId", "name", "items"], json.RootElement[0].EnumerateObject()
            .Select(x => x.Name).ToArray());
        Assert.Equal(["itemId", "name", "quantity", "note", "checkedState"],
            json.RootElement[0].GetProperty("items")[0].EnumerateObject().Select(x => x.Name).ToArray());
        Assert.True(await reader.IsActiveTargetAsync(family.Value, list.Id.Value, item.Id.Value,
            CancellationToken.None));
        Assert.False(await reader.IsActiveTargetAsync(FamilyId.New().Value, list.Id.Value, null,
            CancellationToken.None));
    }
}
