using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using SystemDayOfWeek = System.DayOfWeek;

namespace DomusMind.Infrastructure.Tests.Persistence;

public sealed class TasksCollectionValueComparerTests
{
    [Fact]
    public async Task RoutineDaysOfWeekMutationIsDetectedAndPersisted()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureCreatedAsync();

        var routine = CreateRoutine(RoutineSchedule.Weekly([SystemDayOfWeek.Monday]));
        db.Add(routine);
        await db.SaveChangesAsync();

        ((SystemDayOfWeek[])routine.Schedule.DaysOfWeek)[0] = SystemDayOfWeek.Wednesday;
        db.ChangeTracker.DetectChanges();

        db.Entry(routine.Schedule).Property(x => x.DaysOfWeek).IsModified.Should().BeTrue();
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Set<Routine>().SingleAsync(x => x.Id == routine.Id);
        saved.Schedule.DaysOfWeek.Should().Equal(SystemDayOfWeek.Wednesday);
    }

    [Fact]
    public async Task RoutineDaysOfMonthMutationIsDetectedAndPersisted()
    {
        await using var db = CreateDbContext();
        await db.Database.EnsureCreatedAsync();

        var routine = CreateRoutine(RoutineSchedule.Monthly([5]));
        db.Add(routine);
        await db.SaveChangesAsync();

        ((int[])routine.Schedule.DaysOfMonth)[0] = 12;
        db.ChangeTracker.DetectChanges();

        db.Entry(routine.Schedule).Property(x => x.DaysOfMonth).IsModified.Should().BeTrue();
        await db.SaveChangesAsync();
        db.ChangeTracker.Clear();

        var saved = await db.Set<Routine>().SingleAsync(x => x.Id == routine.Id);
        saved.Schedule.DaysOfMonth.Should().Equal(12);
    }

    private static TasksDbContext CreateDbContext()
    {
        var options = new DbContextOptionsBuilder<TasksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .ConfigureWarnings(warnings => warnings.Throw(CoreEventId.CollectionWithoutComparer))
            .Options;

        return new TasksDbContext(options);
    }

    private static Routine CreateRoutine(RoutineSchedule schedule)
        => Routine.Create(
            RoutineId.New(),
            FamilyId.New(),
            RoutineName.Create("Test routine"),
            RoutineScope.Household,
            RoutineKind.Scheduled,
            HexColor.From("#336699"),
            schedule,
            Array.Empty<MemberId>());
}
