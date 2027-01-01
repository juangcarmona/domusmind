using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class DeleteListCommandHandlerTests
{
    private static ListsDbContext CreateDb()
        => new(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static DeleteList.Handler BuildHandler(
        ListsDbContext? db = null,
        StubListAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new DeleteList.Handler(
            context, new StubListEventLogWriter(),
            auth ?? new StubListAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());
    }

    private static async Task<(ListsDbContext db, SharedList list)> SeedListAsync(
        Action<SharedList>? configure = null)
    {
        var db = CreateDb();
        var list = ListTestHelpers.MakeList(FamilyId.New());
        configure?.Invoke(list);
        list.ClearDomainEvents();
        db.Set<SharedList>().Add(list);
        await db.SaveChangesAsync();
        return (db, list);
    }

    [Fact]
    public async Task Handle_DeletesList_ReturnsTrue()
    {
        var (db, list) = await SeedListAsync();
        var handler = BuildHandler(db: db);

        var result = await handler.Handle(
            new DeleteList.Command(list.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.Should().BeTrue();
    }

    [Fact]
    public async Task Handle_RemovesListFromDatabase()
    {
        var (db, list) = await SeedListAsync();
        var handler = BuildHandler(db: db);

        await handler.Handle(
            new DeleteList.Command(list.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        var remaining = await db.Set<SharedList>().CountAsync();
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Handle_DeletesLinkedList_Succeeds()
    {
        var (db, list) = await SeedListAsync(l =>
        {
            l.LinkToEntity("CalendarEvent", Guid.NewGuid(), DateTime.UtcNow);
            l.ClearDomainEvents();
        });
        var handler = BuildHandler(db: db);

        var result = await handler.Handle(
            new DeleteList.Command(list.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        result.Should().BeTrue();
        var remaining = await db.Set<SharedList>().CountAsync();
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Handle_DeletesListWithItems_RemovesAll()
    {
        var (db, list) = await SeedListAsync(l =>
        {
            l.AddItem(ListItemId.New(), ListItemName.Create("Item A"), null, null, DateTime.UtcNow);
            l.AddItem(ListItemId.New(), ListItemName.Create("Item B"), null, null, DateTime.UtcNow);
            l.ClearDomainEvents();
        });
        var handler = BuildHandler(db: db);

        await handler.Handle(
            new DeleteList.Command(list.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        var remaining = await db.Set<SharedList>()
            .Include(l => l.Items)
            .CountAsync();
        remaining.Should().Be(0);
    }

    [Fact]
    public async Task Handle_ListNotFound_ThrowsListException()
    {
        var handler = BuildHandler();

        var act = async () => await handler.Handle(
            new DeleteList.Command(Guid.NewGuid(), Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.ListNotFound);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsListException()
    {
        var (db, list) = await SeedListAsync();
        var auth = new StubListAuthorizationService { CanAccess = false };
        var handler = BuildHandler(db: db, auth: auth);

        var act = async () => await handler.Handle(
            new DeleteList.Command(list.Id.Value, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.AccessDenied);
    }
}
