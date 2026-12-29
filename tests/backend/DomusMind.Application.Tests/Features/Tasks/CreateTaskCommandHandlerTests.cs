using DomusMind.Modules.Tasks.Contracts;
using static DomusMind.Modules.Tasks.CreateTask;
using DomusMind.Domain.Family;
using DomusMind.Domain.Tasks;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Tasks;

public sealed class CreateTaskCommandHandlerTests
{
    private static TasksDbContext CreateDb()
        => new(new DbContextOptionsBuilder<TasksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static CreateTaskCommandHandler BuildHandler(
        TasksDbContext? db = null,
        StubTasksAuthorizationService? auth = null)
    {
        var context = db ?? CreateDb();
        return new CreateTaskCommandHandler(
            context, new TasksEventLogWriter(context),
            auth ?? new StubTasksAuthorizationService(), new StubAreaReader(), new StubHouseholdReader());
    }

    [Fact]
    public async Task Handle_WithValidInput_ReturnsResponse()
    {
        var handler = BuildHandler();
        var familyId = Guid.NewGuid();

        var result = await handler.Handle(
            new CreateTaskCommand("Buy milk", familyId, null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        result.TaskId.Should().NotBeEmpty();
        result.FamilyId.Should().Be(familyId);
        result.Title.Should().Be("Buy milk");
        result.Status.Should().Be("Pending");
        result.DueDate.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithDueDate_ReturnsDueDate()
    {
        var handler = BuildHandler();

        var result = await handler.Handle(
            new CreateTaskCommand("Take out trash", Guid.NewGuid(), null, "2026-04-10", null, null, Guid.NewGuid()),
            CancellationToken.None);

        result.DueDate.Should().Be("2026-04-10");
        result.DueTime.Should().BeNull();
    }

    [Fact]
    public async Task Handle_WithDueDateTime_ReturnsBothFields()
    {
        var handler = BuildHandler();

        var result = await handler.Handle(
            new CreateTaskCommand("Pick up kids", Guid.NewGuid(), null, "2026-04-10", "15:00", null, Guid.NewGuid()),
            CancellationToken.None);

        result.DueDate.Should().Be("2026-04-10");
        result.DueTime.Should().Be("15:00");
    }

    [Fact]
    public async Task Handle_PersistsTaskToDatabase()
    {
        var db = CreateDb();
        var handler = BuildHandler(db);

        var result = await handler.Handle(
            new CreateTaskCommand("Take out trash", Guid.NewGuid(), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        var saved = await db.Set<HouseholdTask>()
            .SingleOrDefaultAsync(t => t.Id == TaskId.From(result.TaskId));
        saved.Should().NotBeNull();
        saved!.Title.Value.Should().Be("Take out trash");
    }

    [Theory]
    [InlineData("")]
    [InlineData("   ")]
    public async Task Handle_EmptyTitle_ThrowsTasksException(string title)
    {
        var handler = BuildHandler();

        var act = () => handler.Handle(
            new CreateTaskCommand(title, Guid.NewGuid(), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<TasksException>()
            .Where(e => e.Code == TasksErrorCode.InvalidInput);
    }

    [Fact]
    public async Task Handle_AccessDenied_ThrowsTasksException()
    {
        var auth = new StubTasksAuthorizationService { CanAccess = false };
        var handler = BuildHandler(auth: auth);

        var act = () => handler.Handle(
            new CreateTaskCommand("Valid Title", Guid.NewGuid(), null, null, null, null, Guid.NewGuid()),
            CancellationToken.None);

        await act.Should().ThrowAsync<TasksException>()
            .Where(e => e.Code == TasksErrorCode.AccessDenied);
    }
}
