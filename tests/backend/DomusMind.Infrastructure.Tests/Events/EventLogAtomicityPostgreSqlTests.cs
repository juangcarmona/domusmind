using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Domain.Abstractions;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using DomusMind.Modules.Lists.Persistence;
using DomusMind.Tests;
using Microsoft.EntityFrameworkCore;
using Npgsql;
using Xunit.Sdk;

namespace DomusMind.Infrastructure.Tests.Events;

public sealed class EventLogAtomicityPostgreSqlTests
{
    [PostgreSqlFact]
    public async Task SharedList_WhenTwoContextsEditTheSameVersion_RejectsTheStaleWrite()
    {
        var database = await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!);

        try
        {
            var options = new DbContextOptionsBuilder<DomusMindDbContext>()
                .UseNpgsql(database.ConnectionString)
                .Options;
            var familyId = FamilyId.New();
            var listId = ListId.New();

            await using (var setup = new DomusMindDbContext(options))
            {
                setup.Families.Add(Family.Create(
                    familyId,
                    FamilyName.Create("Concurrent list test"),
                    "en",
                    DateTime.UtcNow));
                setup.Lists.Add(SharedList.Create(
                    listId,
                    familyId,
                    ListName.Create("Concurrent list"),
                    ListKind.Create("Shopping"),
                    null,
                    null,
                    null,
                    DateTime.UtcNow));
                await setup.SaveFamiliesAsync();
                await setup.SaveChangesAsync();
                await setup.SaveListsAsync();
            }

            await using var first = new DomusMindDbContext(options);
            await using var second = new DomusMindDbContext(options);
            var firstList = await first.Lists.Include(list => list.Items)
                .SingleAsync(list => list.Id == listId);
            var secondList = await second.Lists.Include(list => list.Items)
                .SingleAsync(list => list.Id == listId);

            firstList.AddItem(ListItemId.New(), ListItemName.Create("Milk"), null, null, DateTime.UtcNow);
            secondList.AddItem(ListItemId.New(), ListItemName.Create("Bread"), null, null, DateTime.UtcNow);

            await first.SaveListsAsync();
            await Assert.ThrowsAsync<DbUpdateConcurrencyException>(() => second.SaveListsAsync());

            await using var verification = new DomusMindDbContext(options);
            var savedList = await verification.Lists.Include(list => list.Items)
                .SingleAsync(list => list.Id == listId);
            Assert.Equal(2, savedList.Version);
            Assert.Single(savedList.Items);
            Assert.Equal("Milk", savedList.Items.Single().Name.Value);
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [PostgreSqlFact]
    public async Task WriteAsync_WhenReactionFails_RollsBackAggregateAndEventLog()
    {
        var database = await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!);

        try
        {
            var options = new DbContextOptionsBuilder<DomusMindDbContext>()
                .UseNpgsql(database.ConnectionString)
                .Options;

            await using (var db = new DomusMindDbContext(options))
            {
                var family = Family.Create(
                    FamilyId.New(),
                    FamilyName.Create("Reaction rollback test"),
                    "en",
                    DateTime.UtcNow);
                db.Families.Add(family);

                var writer = new EventLogWriter(db, new FailingDomainEventDispatcher(db, family.Id), [new DomusMind.Modules.Family.Persistence.FamilyEventCommitParticipant(db.FamilyContext)]);
                var error = await Assert.ThrowsAsync<InvalidOperationException>(
                    () => writer.WriteAsync([family]));
                Assert.Equal("simulated event reaction failure", error.Message);
            }

            await using (var verification = new DomusMindDbContext(options))
            {
                Assert.Equal(0, await verification.Families.CountAsync());
                Assert.Equal(0, await verification.Lists.CountAsync());
                Assert.Equal(0, await verification.EventLog.CountAsync());
            }
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    [PostgreSqlFact]
    public async Task WriteAsync_WhenEventInsertFails_RollsBackAggregateAndEventLog()
    {
        var database = await MigratedTestDatabase.CreateAsync(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")!);

        try
        {
            var options = new DbContextOptionsBuilder<DomusMindDbContext>()
                .UseNpgsql(database.ConnectionString)
                .Options;

            await using (var db = new DomusMindDbContext(options))
            {
                await db.Database.ExecuteSqlRawAsync("""
                    CREATE FUNCTION reject_event_log_insert() RETURNS trigger
                    LANGUAGE plpgsql AS $$
                    BEGIN
                        RAISE EXCEPTION 'simulated event log persistence failure';
                    END;
                    $$;

                    CREATE CONSTRAINT TRIGGER reject_event_log_insert
                    AFTER INSERT ON event_log
                    DEFERRABLE INITIALLY DEFERRED
                    FOR EACH ROW EXECUTE FUNCTION reject_event_log_insert();
                    """);

                var family = Family.Create(
                    FamilyId.New(),
                    FamilyName.Create("Atomicity test"),
                    "en",
                    DateTime.UtcNow);
                db.Families.Add(family);

                var writer = new EventLogWriter(db, null, [new DomusMind.Modules.Family.Persistence.FamilyEventCommitParticipant(db.FamilyContext)]);
                await Assert.ThrowsAnyAsync<Exception>(() => writer.WriteAsync([family]));
            }

            await using (var verification = new DomusMindDbContext(options))
            {
                Assert.Equal(0, await verification.Families.CountAsync());
                Assert.Equal(0, await verification.EventLog.CountAsync());
            }
        }
        finally
        {
            await database.DisposeAsync();
        }
    }

    private sealed class PostgreSqlFactAttribute : FactAttribute
    {
        public PostgreSqlFactAttribute()
        {
            if (string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
                Skip = "Set DOMUSMIND_TEST_POSTGRES to run PostgreSQL-backed persistence tests.";
        }
    }

    private sealed class FailingDomainEventDispatcher(DomusMindDbContext dbContext, FamilyId familyId)
        : IDomainEventDispatcher
    {
        public async Task Dispatch(
            IReadOnlyCollection<IDomainEvent> domainEvents,
            CancellationToken cancellationToken = default)
        {
            var list = SharedList.Create(
                ListId.New(),
                familyId,
                ListName.Create("Reaction rollback"),
                ListKind.Create("shopping"),
                areaId: null,
                linkedEntityType: null,
                linkedEntityId: null,
                DateTime.UtcNow);
            dbContext.Lists.Add(list);
            await new EventLogWriter(dbContext, null, [new ListsEventCommitParticipant(dbContext.ListsContext)]).WriteAsync([list], cancellationToken);
            throw new InvalidOperationException("simulated event reaction failure");
        }
    }
}
