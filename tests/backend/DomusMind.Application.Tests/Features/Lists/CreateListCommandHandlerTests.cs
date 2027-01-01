using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Contracts;
using DomusMind.Domain.Lists;
using DomusMind.Modules.Lists.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Lists;

public sealed class CreateListCommandHandlerTests
{
    private static ListsDbContext CreateDb()
        => new(new DbContextOptionsBuilder<ListsDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CreateList.Handler BuildHandler(
        ListsDbContext? db = null,
        StubListAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new CreateList.Handler(
            context, new StubListEventLogWriter(),
            auth ?? new StubListAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader(), new DomusMind.Application.Tests.Features.Tasks.StubAreaReader());
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var familyId = Guid.NewGuid();
        var handler = BuildHandler();

        var result = await handler.Handle(
            new CreateList.Command(familyId, "Weekly Shopping", "Shopping", null, null, Guid.NewGuid()),
            CancellationToken.None);

        result.ListId.Should().NotBeEmpty();
        result.FamilyId.Should().Be(familyId);
        result.Name.Should().Be("Weekly Shopping");
        result.Kind.Should().Be("Shopping");
    }

    [Fact]
    public async Task Handle_PersistsListToDatabase()
    {
        var db = CreateDb();
        var handler = BuildHandler(db: db);
        var familyId = Guid.NewGuid();

        var result = await handler.Handle(
            new CreateList.Command(familyId, "Emergency Kit", "Preparation", null, null, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<SharedList>()
            .SingleOrDefaultAsync(l => l.Id == ListId.From(result.ListId));
        saved.Should().NotBeNull();
        saved!.Name.Value.Should().Be("Emergency Kit");
    }

    [Fact]
    public async Task Handle_WithAreaId_PersistsAreaId()
    {
        var db = CreateDb();
        var handler = BuildHandler(db: db);
        var areaId = Guid.NewGuid();

        var result = await handler.Handle(
            new CreateList.Command(Guid.NewGuid(), "Kitchen Items", "Shopping", areaId, null, Guid.NewGuid()),
            CancellationToken.None);

        result.AreaId.Should().Be(areaId);
    }

    [Fact]
    public async Task Handle_WithLinkedEntity_PersistsLinkage()
    {
        var handler = BuildHandler();
        var linkedId = Guid.NewGuid();

        var result = await handler.Handle(
            new CreateList.Command(Guid.NewGuid(), "Trip Checklist", "Preparation", null, linkedId, Guid.NewGuid()),
            CancellationToken.None);

        result.LinkedPlanId.Should().Be(linkedId);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyName_ThrowsListException(string name)
    {
        var handler = BuildHandler();

        var act = () => handler.Handle(
            new CreateList.Command(Guid.NewGuid(), name, "Shopping", null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.InvalidInput);
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyKind_ThrowsListException(string kind)
    {
        var handler = BuildHandler();

        var act = () => handler.Handle(
            new CreateList.Command(Guid.NewGuid(), "Shopping", kind, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_WhenAccessDenied_ThrowsListException()
    {
        var auth = new StubListAuthorizationService { CanAccess = false };
        var handler = BuildHandler(auth: auth);

        var act = () => handler.Handle(
            new CreateList.Command(Guid.NewGuid(), "My List", "General", null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<ListException>()
            .Where(e => e.Code == ListErrorCode.AccessDenied);
    }

    [Fact]
    public async Task Handle_WritesListCreatedEventToLog()
    {
        var eventLog = new StubListEventLogWriter();
        var db = CreateDb();
        var handler = new CreateList.Handler(db, eventLog, new StubListAuthorizationService(), new DomusMind.Application.Tests.Features.Tasks.StubHouseholdReader(), new DomusMind.Application.Tests.Features.Tasks.StubAreaReader());

        await handler.Handle(
            new CreateList.Command(Guid.NewGuid(), "Testing Events", "General", null, null, Guid.NewGuid()),
            CancellationToken.None);

        eventLog.WrittenEvents.Should().HaveCount(1);
    }
}
