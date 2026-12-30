using DomusMind.Api.Tests.Guardrails;
using DomusMind.Domain.Calendar.ExternalConnections;
using DomusMind.Domain.Family;
using DomusMind.Modules.Calendar.Jobs;
using DomusMind.Modules.Calendar.Persistence;
using FluentAssertions;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Api.Tests.Calendar;

/// <summary>On PostgreSQL, because a database in memory accepts a query that PostgreSQL cannot run.</summary>
[Collection(ComposedAppCollection.Name)]
public sealed class ExternalCalendarRefreshWorkerTests(ComposedApp app)
{
    [Fact]
    public async Task SelectDueConnectionBatchPrioritizesMostOverdueAndUsesConnectionIdForTies()
    {
        var now = new DateTime(2026, 10, 17, 12, 0, 0, DateTimeKind.Utc);
        var nullDueId = Guid.Parse("00000000-0000-0000-0000-000000000004");
        var olderDueId = Guid.Parse("00000000-0000-0000-0000-000000000003");
        var tieFirstId = Guid.Parse("00000000-0000-0000-0000-000000000001");
        var tieSecondId = Guid.Parse("00000000-0000-0000-0000-000000000002");
        var futureId = Guid.Parse("00000000-0000-0000-0000-000000000005");

        using var scope = app.Services.CreateScope();
        var db = scope.ServiceProvider.GetRequiredService<CalendarDbContext>();
        // Rolled back at the end, so that the refresh of other tests does not find these connections.
        await using var transaction = await db.Database.BeginTransactionAsync();

        var nullDue = CreateConnection(nullDueId, now);
        var olderDue = CreateConnection(olderDueId, now);
        olderDue.RecordSyncSuccess(0, 0, 0, now.AddHours(-3));
        var tieFirst = CreateConnection(tieFirstId, now);
        tieFirst.RecordSyncSuccess(0, 0, 0, now.AddHours(-2));
        var tieSecond = CreateConnection(tieSecondId, now);
        tieSecond.RecordSyncSuccess(0, 0, 0, now.AddHours(-2));
        var future = CreateConnection(futureId, now);
        future.RecordSyncSuccess(0, 0, 0, now.AddMinutes(-59));

        db.AddRange(nullDue, olderDue, tieFirst, tieSecond, future);
        await db.SaveChangesAsync();

        var selected = await ExternalCalendarRefreshWorker.SelectDueConnectionBatch(db, now, batchSize: 1000).ToListAsync();

        selected.Select(connection => connection.Id.Value).Where(new[] { nullDueId, olderDueId, tieFirstId, tieSecondId, futureId }.Contains)
            .Should().Equal(nullDueId, olderDueId, tieFirstId, tieSecondId);
        (await ExternalCalendarRefreshWorker.SelectDueConnectionBatch(db, now, batchSize: 1).ToListAsync()).Should().ContainSingle();
    }

    private static ExternalCalendarConnection CreateConnection(Guid id, DateTime createdAtUtc)
        => ExternalCalendarConnection.Connect(
            ExternalCalendarConnectionId.From(id),
            FamilyId.New(),
            MemberId.New(),
            ExternalCalendarProvider.Microsoft,
            $"provider-account-{id}",
            $"{id}@example.test",
            null,
            null,
            createdAtUtc);
}
