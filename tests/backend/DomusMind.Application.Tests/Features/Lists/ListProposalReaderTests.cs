using DomusMind.Application.Features.Lists;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class ListProposalReaderTests
{
    [Fact]
    public async Task Respects_family_and_archive_filter_and_returns_item_defaults()
    {
        await using var db = new DomusMindDbContext(new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options);
        var family = FamilyId.New();
        var list = SharedList.Create(ListId.New(), family, ListName.Create("Synthetic supplies"),
            ListKind.Create("shopping"), null, null, null, DateTime.UtcNow);
        var item = list.AddItem(ListItemId.New(), ListItemName.Create("Synthetic item"), "3", "note",
            DateTime.UtcNow);
        db.Lists.Add(list);
        await db.SaveChangesAsync();

        var reader = new ListProposalReader(db);
        var active = await reader.FindAsync(family.Value, list.Id.Value, false, CancellationToken.None);
        Assert.NotNull(active);
        var projected = Assert.Single(active.Items);
        Assert.Equal(item.Id.Value, projected.Id);
        Assert.Equal("3", projected.Quantity);
        Assert.Null(await reader.FindAsync(FamilyId.New().Value, list.Id.Value, true, CancellationToken.None));

        list.Archive(DateTime.UtcNow);
        await db.SaveChangesAsync();
        Assert.Null(await reader.FindAsync(family.Value, list.Id.Value, false, CancellationToken.None));
        Assert.NotNull(await reader.FindAsync(family.Value, list.Id.Value, true, CancellationToken.None));
    }
}
