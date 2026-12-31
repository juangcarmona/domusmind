using DomusMind.Application.Features.Chats.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramOneDecisionMigrationPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Only_the_permanent_decision_and_the_daily_summary_survive()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await TelegramAnswerHarness.CreateAsync(f);
        var summary = await f.SummaryAsync();
        await using var db = f.Open();
        var permanent = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        var temporary = Guid.NewGuid();
        var migrator = db.GetService<IMigrator>();
        var change = Assert.Single(db.Database.GetMigrations(), name => name.EndsWith("_KeepOneTelegramDecision"));
        var previous = db.Database.GetMigrations().TakeWhile(name => name != change).Last();

        await migrator.MigrateAsync(previous);
        // The earlier model has columns that the current one no longer maps, so the other rows are copies of the mapped ones.
        await db.Database.ExecuteSqlAsync($"""
            CREATE TEMP TABLE other_grant AS SELECT * FROM telegram_read_grants;
            UPDATE other_grant SET id = {temporary}, expires_at_utc = now() + interval '7 days';
            INSERT INTO telegram_read_grants SELECT * FROM other_grant;
            CREATE TEMP TABLE other_job AS SELECT * FROM telegram_publication_jobs;
            UPDATE other_job SET id = {Guid.NewGuid()}, name = 'School mornings', is_shared_agenda_schedule = false;
            INSERT INTO telegram_publication_jobs SELECT * FROM other_job;
            """);
        // The current model reads the tables of the last migration.
        await migrator.MigrateAsync(change);
        await migrator.MigrateAsync();

        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking().ToListAsync();
        Assert.Equal(2, grants.Count);
        var kept = grants.Single(grant => grant.Id == permanent.Id);
        Assert.Null(kept.RevokedAtUtc);
        Assert.Equal(permanent.Revision, kept.Revision);
        var ended = grants.Single(grant => grant.Id == temporary);
        Assert.NotNull(ended.RevokedAtUtc);
        Assert.Equal(permanent.Revision + 1, ended.Revision);
        var job = Assert.Single(await db.Set<TelegramPublicationJobRecord>().AsNoTracking().ToListAsync());
        Assert.Equal(summary.Id, job.Id);
        Assert.Equal("Enabled", job.State);

        await migrator.MigrateAsync(previous);
        Assert.Contains(change, await db.Database.GetPendingMigrationsAsync());
        Assert.Equal(2, await db.Database.SqlQuery<int>($"SELECT count(*)::integer AS \"Value\" FROM telegram_read_grants WHERE expires_at_utc IS NULL").SingleAsync());
        Assert.Equal(1, await db.Database.SqlQuery<int>($"SELECT count(*)::integer AS \"Value\" FROM telegram_publication_jobs WHERE is_shared_agenda_schedule").SingleAsync());
    }
}
