using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Modules.Tasks.Contracts;
using DomusMind.Modules.Tasks.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Application.Tests.Features.Tasks;

public sealed class TaskReaderTests
{
    private static readonly DateOnly Today = new(2026, 12, 25);

    private static TasksDbContext CreateDb()
        => new(new DbContextOptionsBuilder<TasksDbContext>()
            .UseInMemoryDatabase(Guid.NewGuid().ToString())
            .Options);

    private static async Task<(TasksDbContext Db, FamilyId Family, MemberId Member, HouseholdTask Dated, HouseholdTask Undated, HouseholdTask Done)> SeedAsync()
    {
        var db = CreateDb();
        var family = FamilyId.New();
        var member = MemberId.New();
        var dated = TaskTestHelpers.MakeTask(family, "Dated", Today, new TimeOnly(9, 0));
        dated.Assign(member);
        var undated = TaskTestHelpers.MakeTask(family, "Undated");
        var done = TaskTestHelpers.MakeTask(family, "Done", Today.AddDays(1));
        done.Complete();
        db.Set<HouseholdTask>().AddRange(dated, undated, done, TaskTestHelpers.MakeTask(FamilyId.New(), "Other family", Today));
        await db.SaveChangesAsync();
        return (db, family, member, dated, undated, done);
    }

    [Fact]
    public async Task ListAsync_ScopesToTheFamilyAndFiltersPendingTasksInTheDueWindow()
    {
        var (db, family, _, dated, _, _) = await SeedAsync();
        var reader = new TaskReader(db, new StubHouseholdReader());

        var window = await reader.ListAsync(family.Value,
            new TaskListFilter(PendingOnly: true, DueFrom: Today, DueTo: Today), default);

        window.Should().ContainSingle().Which.Should().BeEquivalentTo(new TaskItem(
            dated.Id.Value, family.Value, "Dated", Today, new TimeOnly(9, 0), "Pending", "#3B82F6", null, dated.AssigneeId!.Value.Value));
    }

    [Fact]
    public async Task ListAsync_IncludesUndatedTasksOnlyWhenAsked()
    {
        var (db, family, _, _, _, _) = await SeedAsync();
        var reader = new TaskReader(db, new StubHouseholdReader());

        var withUndated = await reader.ListAsync(family.Value,
            new TaskListFilter(PendingOnly: true, DueFrom: Today, DueTo: Today, IncludeUndated: true,
                Order: TaskOrder.ByDueDate), default);
        var withoutUndated = await reader.ListAsync(family.Value,
            new TaskListFilter(PendingOnly: true, DueFrom: Today, DueTo: Today), default);

        withUndated.Select(task => task.Title).Should().BeEquivalentTo(["Dated", "Undated"]);
        withoutUndated.Select(task => task.Title).Should().Equal("Dated");
    }

    [Fact]
    public async Task ListAsync_FiltersByAssigneeIdsAndLimit()
    {
        var (db, family, member, dated, undated, done) = await SeedAsync();
        var reader = new TaskReader(db, new StubHouseholdReader());

        (await reader.ListAsync(family.Value, new TaskListFilter(AssigneeId: member.Value), default))
            .Select(task => task.Id).Should().Equal(dated.Id.Value);
        (await reader.ListAsync(family.Value, new TaskListFilter(Ids: [undated.Id.Value, done.Id.Value]), default))
            .Should().HaveCount(2);
        (await reader.ListAsync(family.Value, new TaskListFilter(Limit: 1), default)).Should().HaveCount(1);
    }

    [Fact]
    public async Task GetExistingTaskIdsAsync_ReturnsOnlyIdsOfTheFamily()
    {
        var (db, family, _, dated, _, _) = await SeedAsync();
        var reader = new TaskReader(db, new StubHouseholdReader());

        var found = await reader.GetExistingTaskIdsAsync(family.Value, [dated.Id.Value, Guid.NewGuid()], default);
        var otherFamily = await reader.GetExistingTaskIdsAsync(Guid.NewGuid(), [dated.Id.Value], default);

        found.Should().Equal(dated.Id.Value);
        otherFamily.Should().BeEmpty();
    }

    [Fact]
    public async Task ListRoutinesAsync_ReturnsScheduleAndTargetsAndAppliesTheOwnScheduleRules()
    {
        var db = CreateDb();
        var family = FamilyId.New();
        var member = MemberId.New();
        var weekly = Routine.Create(RoutineId.New(), family, RoutineName.Create("Mondays"), RoutineScope.Members,
            HexColor.From("#3B82F6"), RoutineSchedule.Weekly([DayOfWeek.Friday]),
            [member], new DateTime(2026, 12, 20, 9, 0, 0, DateTimeKind.Utc));
        var paused = Routine.Create(RoutineId.New(), family, RoutineName.Create("Paused"), RoutineScope.Household,
            HexColor.From("#3B82F6"), RoutineSchedule.Daily(), Array.Empty<MemberId>());
        paused.Pause();
        db.Set<Routine>().AddRange(weekly, paused);
        await db.SaveChangesAsync();
        var reader = new TaskReader(db, new StubHouseholdReader());

        var all = await reader.ListRoutinesAsync(family.Value, default);

        all.Should().HaveCount(2);
        all.Single(routine => routine.Name == "Paused").Status.Should().Be("Paused");
        var item = all.Single(routine => routine.Status == "Active");
        item.Name.Should().Be("Mondays");
        item.TargetMemberIds.Should().Equal(member.Value);

        var occurrence = (await reader.ListRoutineOccurrencesAsync(family.Value, Today.AddDays(-7), Today.AddDays(1), default))
            .Should().ContainSingle().Subject;
        occurrence.Date.Should().Be(Today); // 2026-12-25 is a Friday
        occurrence.RoutineId.Should().Be(item.Id);
        occurrence.AppliesTo(member.Value).Should().BeTrue();
        occurrence.AppliesTo(Guid.NewGuid()).Should().BeFalse();
    }
}
