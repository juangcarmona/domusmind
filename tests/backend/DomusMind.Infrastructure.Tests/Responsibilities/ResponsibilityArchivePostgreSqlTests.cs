using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Modules.Responsibilities;
using DomusMind.Modules.Responsibilities.Persistence;
using DomusMind.Modules.Tasks;
using DomusMind.Modules.Tasks.Persistence;
using DomusMind.Domain.Responsibilities.Events;
using DomusMind.Domain.Shared;
using DomusMind.Domain.Tasks;
using DomusMind.Domain.Tasks.Enums;
using DomusMind.Domain.Tasks.ValueObjects;
using DomusMind.Infrastructure.Auth;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Messaging;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Tests.HouseholdAssets;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Xunit;

namespace DomusMind.Infrastructure.Tests.Responsibilities;

public sealed class ResponsibilityArchivePostgreSqlTests(AssetPostgreSqlFixture fixture)
    : IClassFixture<AssetPostgreSqlFixture>
{
    [AssetPostgreSqlFact]
    public async Task Archive_rolls_back_when_the_Tasks_reaction_fails()
    {
        var isolated = new AssetPostgreSqlFixture();
        await isolated.InitializeAsync();
        try
        {
            await using (var db = isolated.CreateContext())
            await using (var areas = isolated.CreateResponsibilitiesContext())
            {
                using var services = new ServiceCollection()
                    .AddSingleton<IDomainEventHandler<ResponsibilityDomainArchived>>(new FailingReaction())
                    .BuildServiceProvider();
                var writer = new EventLogWriter(db, new DomainEventDispatcher(services),
                    [new ResponsibilitiesEventCommitParticipant(areas)]);
                await using var family = isolated.CreateFamilyContext();
                var handler = new ArchiveResponsibilityDomain.Handler(
                    areas, writer, new FamilyAuthorizationService(db), new DomusMind.Modules.Family.HouseholdReader(family));
                await Assert.ThrowsAsync<InvalidOperationException>(() =>
                    handler.Handle(new ArchiveResponsibilityDomain.Command(isolated.AreaId.Value, isolated.UserId), default));
            }

            await using var verify = isolated.CreateContext();
            await using var verifyAreas = isolated.CreateResponsibilitiesContext();
            Assert.False((await verifyAreas.Areas.SingleAsync(x => x.Id == isolated.AreaId)).IsArchived);
            Assert.False(await verify.EventLog.AnyAsync(x => x.EventType == "ResponsibilityDomainArchived"));
        }
        finally { await isolated.DisposeAsync(); }
    }

    [AssetPostgreSqlFact]
    public async Task Archive_event_clears_work_before_the_command_returns()
    {
        var taskId = TaskId.New();
        var routineId = RoutineId.New();
        await using (var seed = fixture.CreateTasksContext())
        {
            var task = HouseholdTask.Create(taskId, fixture.FamilyId, TaskTitle.Create("Pay invoice"),
                null, TaskSchedule.NoSchedule(), HexColor.From("#AABBCC"), fixture.AreaId);
            var routine = Routine.Create(routineId, fixture.FamilyId, RoutineName.Create("Check supplies"),
                RoutineScope.Household, HexColor.From("#AABBCC"),
                RoutineSchedule.Daily(), fixture.AreaId, null);
            task.ClearDomainEvents();
            routine.ClearDomainEvents();
            seed.Set<HouseholdTask>().Add(task);
            seed.Set<Routine>().Add(routine);
            await seed.SaveChangesAsync();
        }

        await using (var db = fixture.CreateContext())
        await using (var areas = fixture.CreateResponsibilitiesContext())
        await using (var tasks = fixture.CreateTasksContext())
        {
            using var services = new ServiceCollection()
                .AddSingleton<IDomainEventHandler<ResponsibilityDomainArchived>>(
                    new ClearArchivedAreaReferences(tasks,
                        new EventLogWriter(db, null, [new TasksEventCommitParticipant(tasks)])))
                .BuildServiceProvider();
            var writer = new EventLogWriter(db, new DomainEventDispatcher(services),
                [new ResponsibilitiesEventCommitParticipant(areas)]);
            await using var family = fixture.CreateFamilyContext();
            var handler = new ArchiveResponsibilityDomain.Handler(
                areas, writer, new FamilyAuthorizationService(db), new DomusMind.Modules.Family.HouseholdReader(family));
            await handler.Handle(new ArchiveResponsibilityDomain.Command(fixture.AreaId.Value, fixture.UserId), default);
        }

        await using var verify = fixture.CreateContext();
        await using var verifyAreas = fixture.CreateResponsibilitiesContext();
        await using var verifyTasks = fixture.CreateTasksContext();
        Assert.True((await verifyAreas.Areas.SingleAsync(x => x.Id == fixture.AreaId)).IsArchived);
        Assert.Null((await verifyTasks.Set<HouseholdTask>().SingleAsync(x => x.Id == taskId)).AreaId);
        Assert.Null((await verifyTasks.Set<Routine>().SingleAsync(x => x.Id == routineId)).AreaId);
        Assert.Equal(1, await verify.EventLog.CountAsync(x => x.EventType == "TaskAreaCleared"));
        Assert.Equal(1, await verify.EventLog.CountAsync(x => x.EventType == "RoutineAreaCleared"));
    }

    private sealed class FailingReaction : IDomainEventHandler<ResponsibilityDomainArchived>
    {
        public Task Handle(ResponsibilityDomainArchived domainEvent, CancellationToken cancellationToken) =>
            Task.FromException(new InvalidOperationException("Synthetic reaction failure."));
    }
}
