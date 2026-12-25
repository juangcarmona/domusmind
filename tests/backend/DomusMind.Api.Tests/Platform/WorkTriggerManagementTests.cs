using System.Net;
using System.Text.Json;
using FluentAssertions;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>
/// UC-MANAGE-WORK-TRIGGER and LC-WORK-TRIGGER through the real Platform host: a new trigger is disabled, a preview runs
/// nothing, a change disables it again and the three grants are separate. Real PostgreSQL, real dispatcher chain.
/// </summary>
public sealed class WorkTriggerManagementTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;

    [Fact]
    public async Task A_preview_lists_the_next_occurrences_and_creates_nothing()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.PostAsync("/api/platform/triggers/preview", Alice, new { atLocal = "09:00", timeZoneId = Zone, count = 3 });

        response.StatusCode.Should().Be(HttpStatusCode.OK);
        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var slots = json.RootElement.GetProperty("occurrences").EnumerateArray().ToList();
        slots.Should().HaveCount(3);
        slots[1].GetProperty("localDate").GetString().Should().NotBe(slots[0].GetProperty("localDate").GetString());
        (await CountAsync(database, "SELECT count(*) FROM platform.work_triggers")).Should().Be(0);
        (await CountAsync(database, "SELECT count(*) FROM platform.trigger_occurrences")).Should().Be(0);
        (await CountAsync(database, "SELECT count(*) FROM platform.work_items")).Should().Be(0);
    }

    [Fact]
    public async Task A_preview_marks_a_nonexistent_local_time_as_skipped()
    {
        await using var host = await AgentApiHost.StartAsync(database, fakeClock: true);
        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 3, 27, 12, 0, 0, TimeSpan.Zero));

        var response = await host.PostAsync("/api/platform/triggers/preview", Alice, new { atLocal = "02:30", timeZoneId = Zone, count = 3 });

        using var json = JsonDocument.Parse(await response.Content.ReadAsStringAsync());
        var slots = json.RootElement.GetProperty("occurrences").EnumerateArray().ToList();
        slots.Should().Contain(s => s.GetProperty("localDate").GetString() == "2027-03-28" && s.GetProperty("skipped").GetString() == "nonexistent_local_time");
    }

    [Fact]
    public async Task A_new_trigger_is_saved_disabled_with_no_grant()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var id = await host.CreateAsync(Alice);

        var trigger = await host.GetTriggerAsync(Alice, id);
        trigger.GetProperty("state").GetString().Should().Be("disabled");
        trigger.GetProperty("job").GetString().Should().Be(Job);
        trigger.GetProperty("owner").GetGuid().Should().Be(Alice);
        var grants = trigger.GetProperty("grants");
        grants.GetProperty("source").GetBoolean().Should().BeFalse();
        grants.GetProperty("execution").GetBoolean().Should().BeFalse();
        grants.GetProperty("publication").GetBoolean().Should().BeFalse();
        (await CountAsync(database, "SELECT count(*) FROM platform.work_items")).Should().Be(0);
    }

    [Theory]
    [InlineData("rm -rf /", "09:00", Zone)]
    [InlineData(Job, "25:00", Zone)]
    [InlineData(Job, "09:00", "Not/AZone")]
    [InlineData(Job, "09:00", "")]
    public async Task An_unsupported_job_or_an_invalid_schedule_is_refused_and_nothing_is_stored(string job, string at, string zone)
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var response = await host.PostAsync("/api/platform/triggers", Alice, NewTrigger(at, zone, job));

        response.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        (await CountAsync(database, "SELECT count(*) FROM platform.work_triggers")).Should().Be(0);
    }

    [Fact]
    public async Task Only_a_household_operator_can_manage_triggers()
    {
        await using var host = await AgentApiHost.StartAsync(database);

        var anonymous = await host.Client.PostAsync("/api/platform/triggers/preview", JsonContent("09:00"));
        var member = await host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/platform/triggers", Alice, NewTrigger()));
        var noHousehold = await host.Client.SendAsync(host.AsOperator(HttpMethod.Post, "/api/platform/triggers", AgentApiHost.Outsider, NewTrigger()));

        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        member.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        noHousehold.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task A_trigger_cannot_be_read_or_changed_from_another_household()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.CreateAsync(Alice);

        var list = await host.SendAsync(HttpMethod.Get, "/api/platform/triggers", AgentApiHost.Carol);
        var enable = await host.PostAsync($"/api/platform/triggers/{id}/enable", AgentApiHost.Carol);

        list.EnumerateArray().Should().BeEmpty();
        enable.StatusCode.Should().Be(HttpStatusCode.NotFound);
        (await host.GetTriggerAsync(Alice, id)).GetProperty("state").GetString().Should().Be("disabled");
    }

    [Fact]
    public async Task Enable_pause_resume_and_remove_follow_the_lifecycle()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.CreateAsync(Alice);
        string State() => host.GetTriggerAsync(Alice, id).GetAwaiter().GetResult().GetProperty("state").GetString()!;

        (await host.PostAsync($"/api/platform/triggers/{id}/resume", Alice)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await host.PostAsync($"/api/platform/triggers/{id}/pause", Alice)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        State().Should().Be("enabled");
        (await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice)).StatusCode.Should().Be(HttpStatusCode.Conflict);
        (await host.PostAsync($"/api/platform/triggers/{id}/pause", Alice)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        State().Should().Be("paused");
        (await host.PostAsync($"/api/platform/triggers/{id}/resume", Alice)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        State().Should().Be("enabled");
        (await host.Client.SendAsync(host.AsOperator(HttpMethod.Delete, $"/api/platform/triggers/{id}", Alice))).StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice)).StatusCode.Should().Be(HttpStatusCode.NotFound);
    }

    [Fact]
    public async Task Changing_the_schedule_of_an_enabled_trigger_disables_it_and_raises_the_revision()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.CreateAsync(Alice);
        await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice);
        var before = (await host.GetTriggerAsync(Alice, id)).GetProperty("revision").GetInt64();

        var response = await host.Client.SendAsync(host.AsOperator(HttpMethod.Put, $"/api/platform/triggers/{id}", Alice, new { atLocal = "07:30", timeZoneId = "Europe/London" }));

        response.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var trigger = await host.GetTriggerAsync(Alice, id);
        trigger.GetProperty("state").GetString().Should().Be("disabled");
        trigger.GetProperty("atLocal").GetString().Should().Be("07:30");
        trigger.GetProperty("timeZoneId").GetString().Should().Be("Europe/London");
        trigger.GetProperty("revision").GetInt64().Should().BeGreaterThan(before);
    }

    [Fact]
    public async Task The_three_grants_are_separate_and_enabling_changes_none_of_them()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        var id = await host.CreateAsync(Alice);

        (await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { source = true })).StatusCode.Should().Be(HttpStatusCode.NoContent);
        await host.PostAsync($"/api/platform/triggers/{id}/enable", Alice);

        var grants = (await host.GetTriggerAsync(Alice, id)).GetProperty("grants");
        grants.GetProperty("source").GetBoolean().Should().BeTrue();
        grants.GetProperty("execution").GetBoolean().Should().BeFalse();
        grants.GetProperty("publication").GetBoolean().Should().BeFalse();

        await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { execution = true });
        await host.PostAsync($"/api/platform/triggers/{id}/grants", Alice, new { source = false });
        grants = (await host.GetTriggerAsync(Alice, id)).GetProperty("grants");
        grants.GetProperty("source").GetBoolean().Should().BeFalse();
        grants.GetProperty("execution").GetBoolean().Should().BeTrue();
        grants.GetProperty("publication").GetBoolean().Should().BeFalse();
        (await host.GetTriggerAsync(Alice, id)).GetProperty("state").GetString().Should().Be("enabled");
    }

    private static StringContent JsonContent(string at) =>
        new($$"""{"atLocal":"{{at}}","timeZoneId":"{{Zone}}"}""", System.Text.Encoding.UTF8, "application/json");
}
