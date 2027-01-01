using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class RenameListCommandHandlerTests
{
    private static ListsDbContext CreateDb()
        => new(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static RenameList.Handler BuildHandler(
        ListsDbContext? db = null,
        StubListAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new RenameList.Handler(
            context, new StubListEventLogWriter(),
            auth ?? new StubListAuthorizationService(),
            new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader());
    }

    private static async Task<(ListsDbContext db, SharedList list)> SeedListAsync()
    {
        var db = CreateDb();
        var list = ListTestHelpers.MakeList(FamilyId.New());
        list.ClearDomainEvents();
        db.Set<SharedList>().Add(list);
        await db.SaveChangesAsync();
        return (db, list);
    }

    [Fact]
    public async Task Handle_RenamesList_ReturnsNewName()
    {
        var (db, list) = await SeedListAsync();
        var handler = BuildHandler(db: db);

        var result = await handler.Handle(
            new RenameList.Command(list.Id.Value, "Renamed List", Guid.NewGuid()),
            CancellationToken.None);

        result.ListId.Should().Be(list.Id.Value);
        result.Name.Should().Be("Renamed List");
    }

    [Fact]
    public async Task Handle_PersistsNewName()
    {
        var (db, list) = await SeedListAsync();
        var handler = BuildHandler(db: db);

        await handler.Handle(
            new RenameList.Command(list.Id.Value, "Persisted Name", Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<SharedList>().SingleAsync(l => l.Id == list.Id);
        saved.Name.Value.Should().Be("Persisted Name");
    }

    [Theory]
    [InlineData("   ")]
    [InlineData("")]
    [InlineData(null)]
    public async Task Validator_EmptyName_ReportsNameRequired(string? name)
    {
        var result = await new RenameList.Validator().Validate(
            new RenameList.Command(Guid.NewGuid(), name!, Guid.NewGuid()),
            CancellationToken.None);

        result.Errors.Should().Equal(RenameList.Validator.NameRequired);
    }

    [Fact]
    public async Task Handle_ListNotFound_ThrowsListException()
    {
        var handler = BuildHandler();

        var act = async () => await handler.Handle(
            new RenameList.Command(Guid.NewGuid(), "Name", Guid.NewGuid()),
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
            new RenameList.Command(list.Id.Value, "New Name", Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.AccessDenied);
    }
}
