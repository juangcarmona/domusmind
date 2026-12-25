using DomusMind.Application.Features.Tasks.OnAreaArchived;
using DomusMind.Domain.Family;
using DomusMind.Domain.Responsibilities;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Tasks;

public sealed class ClearArchivedAreaReferencesTests
{
    [Fact]
    public async Task Archive_event_clears_only_the_households_task_and_routine_and_is_idempotent()
    {
        var options = new DbContextOptionsBuilder<DomusMindDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString()).Options;
        await using var db = new DomusMindDbContext(options);
        var family = FamilyId.New();
        var otherFamily = FamilyId.New();
        var area = ResponsibilityDomainId.New();
        var task = MakeTask(family, area);
        var otherTask = MakeTask(otherFamily, area);
        var routine = Routine.Create(RoutineId.New(), family, RoutineName.Create("Check supplies"),
            RoutineScope.Household, RoutineKind.Cue, HexColor.From("#AABBCC"),
            RoutineSchedule.Daily(), area, null);
        task.ClearDomainEvents();
        otherTask.ClearDomainEvents();
        routine.ClearDomainEvents();
        db.Set<HouseholdTask>().AddRange(task, otherTask);
        db.Set<Routine>().Add(routine);
        await db.SaveChangesAsync();

        var handler = new ClearArchivedAreaReferences(db, new EventLogWriter(db));
        var archived = new ResponsibilityDomainArchived(Guid.NewGuid(), area.Value, family.Value, DateTime.UtcNow);
        await handler.Handle(archived, default);
        await handler.Handle(archived, default);

        Assert.Null(task.AreaId);
        Assert.Null(routine.AreaId);
        Assert.Equal(area, otherTask.AreaId);
        Assert.Equal(1, await db.EventLog.CountAsync(x => x.EventType == "TaskAreaCleared"));
        Assert.Equal(1, await db.EventLog.CountAsync(x => x.EventType == "RoutineAreaCleared"));
    }

    private static HouseholdTask MakeTask(FamilyId family, ResponsibilityDomainId area) =>
        HouseholdTask.Create(TaskId.New(), family, TaskTitle.Create("Pay invoice"), null,
            TaskSchedule.NoSchedule(), HexColor.From("#AABBCC"), area);
}
