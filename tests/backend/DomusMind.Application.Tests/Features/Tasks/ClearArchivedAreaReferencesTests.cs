using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Tasks;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Tasks;

public sealed class ClearArchivedAreaReferencesTests
{
    private static TasksDbContext CreateDb()
        => new(new DbContextOptionsBuilder<TasksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    [Fact]
    public async Task Handle_ClearsAreaFromTasksAndRoutinesOfTheFamilyAndLeavesOthersUntouched()
    {
        var db = CreateDb();
        var familyId = FamilyId.New();
        var area = ResponsibilityDomainId.New();
        var otherArea = ResponsibilityDomainId.New();
        var task = HouseholdTask.Create(TaskId.New(), familyId, TaskTitle.Create("Clean kitchen"), null,
            TaskSchedule.NoSchedule(), HexColor.From("#3B82F6"), area);
        var otherTask = HouseholdTask.Create(TaskId.New(), familyId, TaskTitle.Create("Water plants"), null,
            TaskSchedule.NoSchedule(), HexColor.From("#3B82F6"), otherArea);
        var routine = Routine.Create(RoutineId.New(), familyId, RoutineName.Create("Weekly cleanup"),
            RoutineScope.Household, RoutineKind.Scheduled, HexColor.From("#3B82F6"),
            RoutineSchedule.Weekly([DayOfWeek.Monday]), area, Array.Empty<MemberId>());
        db.Set<HouseholdTask>().AddRange(task, otherTask);
        db.Set<Routine>().Add(routine);
        await db.SaveChangesAsync();
        task.ClearDomainEvents();
        otherTask.ClearDomainEvents();
        routine.ClearDomainEvents();
        var writer = new TasksEventLogWriter(db);
        var handler = new ClearArchivedAreaReferences(db, writer);

        await handler.Handle(
            new ResponsibilityDomainArchived(Guid.NewGuid(), area.Value, familyId.Value, DateTime.UtcNow),
            CancellationToken.None);

        (await db.Set<HouseholdTask>().SingleAsync(t => t.Id == task.Id)).AreaId.Should().BeNull();
        (await db.Set<HouseholdTask>().SingleAsync(t => t.Id == otherTask.Id)).AreaId.Should().Be(otherArea);
        (await db.Set<Routine>().SingleAsync(r => r.Id == routine.Id)).AreaId.Should().BeNull();
        db.EventLog().Select(e => e.EventType).Should().BeEquivalentTo(["TaskAreaCleared", "RoutineAreaCleared"]);
    }

    [Fact]
    public async Task Handle_IgnoresTheSameAreaInAnotherFamily()
    {
        var db = CreateDb();
        var area = ResponsibilityDomainId.New();
        var task = HouseholdTask.Create(TaskId.New(), FamilyId.New(), TaskTitle.Create("Other family task"), null,
            TaskSchedule.NoSchedule(), HexColor.From("#3B82F6"), area);
        db.Set<HouseholdTask>().Add(task);
        await db.SaveChangesAsync();
        task.ClearDomainEvents();
        var handler = new ClearArchivedAreaReferences(db, new TasksEventLogWriter(db));

        await handler.Handle(
            new ResponsibilityDomainArchived(Guid.NewGuid(), area.Value, Guid.NewGuid(), DateTime.UtcNow),
            CancellationToken.None);

        (await db.Set<HouseholdTask>().SingleAsync()).AreaId.Should().Be(area);
        db.EventLog().Should().BeEmpty();
    }
}
