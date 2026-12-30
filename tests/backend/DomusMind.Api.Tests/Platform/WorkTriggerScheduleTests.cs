using System.Net;
using FluentAssertions;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// Scheduled occurrences through the real Platform host (FR-WORK-TRIGGERS, BR-TRIGGER-IS-NOT-PUBLICATION): one durable
/// identity per local slot, no late run, clock changes, overlap, restart and a manual run that uses no slot.
/// Winter Madrid is UTC+1, so 09:00 local is 08:00 UTC.
/// </summary>
public sealed class WorkTriggerScheduleTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    private static Task<long> Work() => CountAsync(DatabaseOf, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run'");

    private static AgentApiDatabase DatabaseOf = null!;

    private async Task<AgentApiHost> StartAsync(FakeJobSource source, DateTimeOffset? now = null, bool hostedTick = false, string runDeadline = "00:10:00")
    {
        DatabaseOf = database;
        return await TriggerEngineDriver.StartTriggerHostAsync(database, source, now ?? Morning, hostedTick, runDeadline);
    }

    [Fact]
    public async Task An_enabled_trigger_creates_one_occurrence_at_its_local_time_and_queues_one_agent_run()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);

        host.Clock!.SetUtcNow(Morning.AddMinutes(119));
        await host.TickAsync();
        (await host.OccurrencesAsync(Alice, id)).Should().BeEmpty();

        host.Clock.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().ContainSingle();
        occurrences[0].GetProperty("origin").GetString().Should().Be("scheduled");
        occurrences[0].GetProperty("status").GetString().Should().Be("running");
        occurrences[0].GetProperty("owner").GetGuid().Should().Be(Alice);
        occurrences[0].GetProperty("grants").GetProperty("publication").GetBoolean().Should().BeFalse();
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task Two_processes_scanning_the_same_slot_create_one_occurrence_and_one_run()
    {
        var source = new FakeJobSource();
        await using var first = await StartAsync(source);
        await using var second = await StartAsync(source);
        var id = await first.ReadyTriggerAsync(Alice);
        first.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        second.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));

        await Task.WhenAll(first.TickAsync(), second.TickAsync(), first.TickAsync(), second.TickAsync());

        (await first.OccurrencesAsync(Alice, id)).Should().ContainSingle();
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task Pausing_stops_the_slot_and_enabling_after_the_time_does_not_run_it_late()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);
        await host.PostAsync($"/api/platform/triggers/{id}/pause", Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        await host.PostAsync($"/api/platform/triggers/{id}/resume", Alice);
        await host.TickAsync();

        (await host.OccurrencesAsync(Alice, id)).Should().BeEmpty();
        (await Work()).Should().Be(0);
        source.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_slot_not_started_within_thirty_minutes_does_not_run_late_and_after_a_long_stop_only_the_latest_is_recorded()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);

        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 1, 18, 10, 0, 0, TimeSpan.Zero));
        await host.TickAsync();
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().ContainSingle();
        occurrences[0].GetProperty("localDate").GetString().Should().Be("2027-01-18");
        occurrences[0].GetProperty("status").GetString().Should().Be("did_not_run");
        occurrences[0].GetProperty("cause").GetString().Should().Be("start_window_passed");
        (await Work()).Should().Be(0);
        source.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_repeated_local_time_runs_once_at_its_first_instant()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source, new DateTimeOffset(2027, 10, 30, 12, 0, 0, TimeSpan.Zero));
        var id = await host.ReadyTriggerAsync(Alice, "02:30");

        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 10, 31, 0, 31, 0, TimeSpan.Zero));
        await host.TickAsync();
        host.Clock.SetUtcNow(new DateTimeOffset(2027, 10, 31, 1, 31, 0, TimeSpan.Zero));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().ContainSingle();
        occurrences[0].GetProperty("dueAt").GetDateTimeOffset().Should().Be(new DateTimeOffset(2027, 10, 31, 0, 30, 0, TimeSpan.Zero));
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task A_nonexistent_local_time_is_recorded_as_skipped_and_runs_nothing()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source, new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.Zero));
        var id = await host.ReadyTriggerAsync(Alice, "02:30");

        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 3, 28, 1, 31, 0, TimeSpan.Zero));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().ContainSingle();
        occurrences[0].GetProperty("status").GetString().Should().Be("skipped");
        occurrences[0].GetProperty("cause").GetString().Should().Be("nonexistent_local_time");
        (await Work()).Should().Be(0);
    }

    [Fact]
    public async Task A_slot_due_while_another_occurrence_runs_does_not_run_and_is_recorded()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source, runDeadline: "02:00:00");
        var id = await host.ReadyTriggerAsync(Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(1).AddMinutes(55));
        (await host.PostAsync($"/api/platform/triggers/{id}/runs", Alice)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await host.PostAsync($"/api/platform/triggers/{id}/runs", Alice)).StatusCode.Should().Be(HttpStatusCode.Conflict);

        host.Clock.SetUtcNow(Morning.AddHours(2).AddMinutes(5));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().HaveCount(2);
        var scheduled = occurrences.Single(o => o.GetProperty("origin").GetString() == "scheduled");
        scheduled.GetProperty("status").GetString().Should().Be("did_not_run");
        scheduled.GetProperty("cause").GetString().Should().Be("overlap");
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task A_manual_run_before_the_schedule_does_not_use_up_the_scheduled_occurrence()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);
        (await host.PostAsync($"/api/platform/triggers/{id}/runs", Alice)).StatusCode.Should().Be(HttpStatusCode.Accepted);
        (await host.AnswerNextAsync("The dentist is on Monday.")).Should().NotBeNull();
        await host.TickAsync();

        source.Reading = source.Reading with { Version = "v2" };
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Select(o => o.GetProperty("origin").GetString()).Should().BeEquivalentTo("manual", "scheduled");
        occurrences.Single(o => o.GetProperty("origin").GetString() == "manual").GetProperty("status").GetString().Should().Be("completed");
        occurrences.Single(o => o.GetProperty("origin").GetString() == "scheduled").GetProperty("status").GetString().Should().Be("running");
    }

    [Fact]
    public async Task The_hosted_scheduler_creates_the_occurrence_without_any_manual_tick()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source, hostedTick: true);
        var id = await host.ReadyTriggerAsync(Alice);

        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        List<System.Text.Json.JsonElement> occurrences = [];
        for (var attempt = 0; attempt < 60 && occurrences.Count == 0; attempt++)
        {
            host.Clock.Advance(TimeSpan.FromMilliseconds(200));
            await Task.Delay(100);
            occurrences = await host.OccurrencesAsync(Alice, id);
        }

        occurrences.Should().ContainSingle();
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task A_pending_occurrence_left_by_a_crash_runs_once_and_a_changed_trigger_invalidates_it()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);
        var other = await host.ReadyTriggerAsync(Alice);
        await InsertPendingAsync(id, "s:2027-01-15", 0);
        await InsertPendingAsync(other, "s:2027-01-15", 0);
        await host.Client.SendAsync(host.AsOperator(HttpMethod.Put, $"/api/platform/triggers/{other}", Alice, new { atLocal = "10:00", timeZoneId = Zone }));

        await host.TickAsync();
        await host.TickAsync();

        (await host.OccurrencesAsync(Alice, id)).Single().GetProperty("status").GetString().Should().Be("running");
        var changed = (await host.OccurrencesAsync(Alice, other)).Single();
        changed.GetProperty("status").GetString().Should().Be("skipped");
        changed.GetProperty("cause").GetString().Should().Be("trigger_changed");
        (await Work()).Should().Be(1);
    }

    [Fact]
    public async Task A_pending_occurrence_found_after_its_window_is_not_run_late()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source);
        var id = await host.ReadyTriggerAsync(Alice);
        await InsertPendingAsync(id, "s:2027-01-15", 0, new DateTimeOffset(2027, 1, 15, 8, 0, 0, TimeSpan.Zero));

        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 1, 15, 9, 0, 0, TimeSpan.Zero));
        await host.TickAsync();

        var occurrence = (await host.OccurrencesAsync(Alice, id)).Single();
        occurrence.GetProperty("status").GetString().Should().Be("did_not_run");
        occurrence.GetProperty("cause").GetString().Should().Be("start_window_passed");
        (await Work()).Should().Be(0);
        source.Reads.Should().Be(0);
    }

    [Fact]
    public async Task A_persisted_weekly_schedule_produces_one_slot_at_the_weekend_time()
    {
        var source = new FakeJobSource();
        await using var host = await StartAsync(source, Morning.AddDays(1));
        var id = await host.ReadyTriggerAsync(Alice, "08:00");
        await using (var connection = new Npgsql.NpgsqlConnection(database.ConnectionString))
        {
            await connection.OpenAsync();
            await using var command = new Npgsql.NpgsqlCommand("""
                UPDATE platform.work_triggers
                SET weekly_at_local = ARRAY['10:30', '08:00', '08:00', '08:00', '08:00', '08:00', '10:30']::time[]
                WHERE id = @id
                """, connection);
            command.Parameters.AddWithValue("id", id);
            await command.ExecuteNonQueryAsync();
        }

        host.Clock!.SetUtcNow(Morning.AddDays(1).AddHours(1).AddMinutes(1));
        await host.TickAsync();
        (await host.OccurrencesAsync(Alice, id)).Should().BeEmpty();

        var weekend = Morning.AddDays(1).AddHours(3).AddMinutes(30);
        host.Clock.SetUtcNow(weekend.AddMinutes(1));
        await host.TickAsync();
        await host.TickAsync();

        var occurrence = (await host.OccurrencesAsync(Alice, id)).Should().ContainSingle().Subject;
        occurrence.GetProperty("dueAt").GetDateTimeOffset().Should().Be(weekend);
        (await Work()).Should().Be(1);
    }

    private async Task InsertPendingAsync(Guid trigger, string key, long definitionRevision, DateTimeOffset? dueAt = null)
    {
        var due = dueAt ?? new DateTimeOffset(2027, 1, 15, 8, 0, 0, TimeSpan.Zero);
        await using var connection = new Npgsql.NpgsqlConnection(database.ConnectionString);
        await connection.OpenAsync();
        await using var command = new Npgsql.NpgsqlCommand("""
            INSERT INTO platform.trigger_occurrences
                (id, trigger_id, household_id, origin, key, local_date, due_at, status, owner_id, definition_revision, source_granted, execution_granted,
                 publication_granted, delivery, revision, created_at, updated_at)
            SELECT gen_random_uuid(), id, household_id, 'scheduled', @key, DATE '2027-01-15', @due, 'pending', owner_id, @revision, false, false, false, 'none', 0, now(), now()
            FROM platform.work_triggers WHERE id = @id
            """, connection);
        command.Parameters.AddWithValue("key", key);
        command.Parameters.AddWithValue("due", due);
        command.Parameters.AddWithValue("id", trigger);
        command.Parameters.AddWithValue("revision", definitionRevision);
        await command.ExecuteNonQueryAsync();
    }
}
