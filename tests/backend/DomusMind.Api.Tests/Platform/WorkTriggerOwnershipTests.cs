using System.Net;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

/// <summary>Ownership of a trigger moves and rolls back without creating, repeating or cancelling any occurrence (FR-WORK-TRIGGERS, LC-WORK-TRIGGER).</summary>
public sealed class WorkTriggerOwnershipTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private static readonly Guid Alice = AgentApiHost.Alice;
    private static readonly Guid Brian = AgentApiHost.Brian;
    private static readonly DateTimeOffset Morning = new(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);

    private static string Owner(Guid trigger) => $"/api/platform/triggers/{trigger}/owner";

    [Fact]
    public async Task Each_occurrence_keeps_the_one_owner_it_was_created_under_across_a_transfer_and_a_rollback()
    {
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource { Reading = new(DomusMind.Modules.Platform.Contracts.JobSourceStatus.Unavailable) }, Morning);
        var id = await host.ReadyTriggerAsync(Alice);
        (await host.PostAsync(Owner(id), Alice, new { ownerId = Brian })).StatusCode.Should().Be(HttpStatusCode.NoContent);

        host.Clock!.SetUtcNow(new DateTimeOffset(2027, 1, 15, 8, 1, 0, TimeSpan.Zero));
        await host.TickAsync();
        (await host.PostAsync($"{Owner(id)}/rollback", Alice)).StatusCode.Should().Be(HttpStatusCode.NoContent);
        host.Clock.SetUtcNow(new DateTimeOffset(2027, 1, 16, 8, 1, 0, TimeSpan.Zero));
        await host.TickAsync();

        var occurrences = await host.OccurrencesAsync(Alice, id);
        occurrences.Should().HaveCount(2);
        occurrences.Single(o => o.GetProperty("localDate").GetString() == "2027-01-15").GetProperty("owner").GetGuid().Should().Be(Brian);
        occurrences.Single(o => o.GetProperty("localDate").GetString() == "2027-01-16").GetProperty("owner").GetGuid().Should().Be(Alice);
        (await host.GetTriggerAsync(Alice, id)).GetProperty("owner").GetGuid().Should().Be(Alice);
    }

    [Fact]
    public async Task Moving_ownership_back_and_forth_while_the_slot_is_scanned_never_makes_a_second_occurrence()
    {
        var source = new FakeJobSource();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, Morning);
        var id = await host.ReadyTriggerAsync(Alice);
        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));

        var moves = Task.Run(async () =>
        {
            for (var i = 0; i < 4; i++)
            {
                await host.PostAsync(Owner(id), Alice, new { ownerId = Brian });
                await host.PostAsync($"{Owner(id)}/rollback", Alice);
            }
        });
        await Task.WhenAll(host.TickAsync(), host.TickAsync(), host.TickAsync(), moves);

        (await host.OccurrencesAsync(Alice, id)).Should().ContainSingle();
        (await CountAsync(database, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run'")).Should().Be(1);
    }

    [Fact]
    public async Task The_new_owner_must_belong_to_the_household_and_a_rollback_needs_a_previous_owner()
    {
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning);
        var id = await host.ReadyTriggerAsync(Alice);

        var outsider = await host.PostAsync(Owner(id), Alice, new { ownerId = AgentApiHost.Outsider });
        var otherHousehold = await host.PostAsync(Owner(id), Alice, new { ownerId = AgentApiHost.Carol });
        var same = await host.PostAsync(Owner(id), Alice, new { ownerId = Alice });
        var nothingToRollBack = await host.PostAsync($"{Owner(id)}/rollback", Alice);

        outsider.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        otherHousehold.StatusCode.Should().Be(HttpStatusCode.UnprocessableEntity);
        same.StatusCode.Should().Be(HttpStatusCode.Conflict);
        nothingToRollBack.StatusCode.Should().Be(HttpStatusCode.Conflict);
    }

    [Fact]
    public async Task An_owner_who_has_left_the_household_stops_the_run_as_not_allowed()
    {
        var households = new Leavers();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), Morning,
            configure: services => services.AddScoped<DomusMind.Application.Abstractions.Security.IUserFamilyAccessReader>(_ => households));
        var id = await host.ReadyTriggerAsync(Alice);
        await host.PostAsync(Owner(id), Alice, new { ownerId = Brian });
        households.Left.Add(Brian);

        host.Clock!.SetUtcNow(Morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();

        var occurrence = (await host.OccurrencesAsync(Alice, id)).Should().ContainSingle().Subject;
        occurrence.GetProperty("result").GetString().Should().Be("not_allowed");
        occurrence.GetProperty("cause").GetString().Should().Be("owner_not_in_household");
        (await CountAsync(database, "SELECT count(*) FROM platform.work_items WHERE kind = 'trigger-run'")).Should().Be(0);
    }

    private sealed class Leavers : DomusMind.Application.Abstractions.Security.IUserFamilyAccessReader
    {
        public HashSet<Guid> Left { get; } = [];

        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(Left.Contains(userId) ? null : userId == Alice || userId == Brian ? AgentApiHost.Household : null);
    }
}
