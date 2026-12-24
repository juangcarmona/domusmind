using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Platform.Tests;

/// <summary>
/// ADR-0028 decisions 3 and 4 and ADR-0022 decision 5: the routing of a request is decided once, before its first model
/// call, and stored on the root. Every part reads the root's routing and can only tighten it; every model call is charged to
/// the one budget of the root.
/// </summary>
[Collection(PlatformCollection.Name)]
public sealed class ModelRoutingTests(PlatformDatabase database)
{
    private static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Household = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");

    private static string Payload() =>
        $$"""{"text":"What do we know about the boiler?","requestedBy":"{{Alice}}","familyId":"{{Household}}"}""";

    private static async Task<WorkLease> ClaimedRootAsync(PlatformHarness host)
    {
        await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), payload: Payload());
        return (await host.ClaimAsync())!;
    }

    private static async Task<WorkLease> ClaimedChildAsync(PlatformHarness host, WorkLease root)
    {
        using (var scope = host.Scope())
        {
            var owl = (await scope.ServiceProvider.GetRequiredService<IAgentAuthority>()
                .DeriveAsync(new WorkTokenSubject(root.Id.Value, root.Generation), CancellationToken.None)).Principal!;
            await scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandHandler<DelegateWork.Command, CallResult<DomusMind.Agents.Contracts.DelegatedWorkResponse>>>()
                .Handle(new DelegateWork.Command(owl, "beaver", "Boiler papers", "boiler", "documents"), CancellationToken.None);
        }

        return (await host.ClaimAsync("host-2"))!;
    }

    private static async Task ExecuteAsync(PlatformHarness host, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<T> ScalarAsync<T>(PlatformHarness host, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        return (T)(await command.ExecuteScalarAsync())!;
    }

    private static async Task<T> CallsAsync<T>(PlatformHarness host, Func<IWorkModelCalls, Task<T>> action)
    {
        using var scope = host.Scope();
        return await action(scope.ServiceProvider.GetRequiredService<IWorkModelCalls>());
    }

    [Fact]
    public void An_agent_with_a_document_tool_is_local_only_and_so_is_the_agent_that_delegates_to_it()
    {
        ModelRouting.Decide("beaver", "What do we know about the boiler?").Should().Be(WorkRoutings.LocalOnly);
        ModelRouting.Decide("owl", "What do we know about the boiler?").Should().Be(WorkRoutings.LocalOnly, "Owl hands the document part to Beaver");
    }

    [Fact]
    public void An_unknown_agent_and_a_document_marked_input_are_local_only()
    {
        ModelRouting.Decide("unknown-agent", "Hello").Should().Be(WorkRoutings.LocalOnly);
        ModelRouting.Decide(agentHasDocumentTools: false, documentMarked: true).Should().Be(WorkRoutings.LocalOnly);
    }

    [Fact]
    public void Only_an_agent_without_document_tools_and_without_a_document_mark_may_use_a_hosted_endpoint()
    {
        ModelRouting.Decide(agentHasDocumentTools: false, documentMarked: false).Should().Be(WorkRoutings.HostedAllowed);
        ModelRouting.Decide(agentHasDocumentTools: true, documentMarked: false).Should().Be(WorkRoutings.LocalOnly);
    }

    [Fact]
    public async Task A_request_is_stored_local_only_before_its_first_model_call()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var id = await host.EnqueueAsync(payload: Payload());

        (await ScalarAsync<string>(host, "SELECT routing FROM platform.work_items WHERE id=@id", ("id", id.Value))).Should().Be("local_only");
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_budgets WHERE root_id=@id AND model_calls_used = 0", ("id", id.Value))).Should().Be(1);
    }

    [Fact]
    public async Task The_routing_given_at_creation_is_the_one_stored()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);

        var id = await host.WithQueueAsync(q => q.EnqueueAsync(new EnqueueRequest(
            "agent-request", "owl", Payload(), Guid.NewGuid().ToString("N"), host.Clock.GetUtcNow() + TimeSpan.FromHours(1), 3, Routing: WorkRoutings.HostedAllowed), CancellationToken.None));

        (await ScalarAsync<string>(host, "SELECT routing FROM platform.work_items WHERE id=@id", ("id", id.Value))).Should().Be("hosted_allowed");
    }

    [Fact]
    public async Task A_part_reads_the_routing_of_its_root_and_cannot_loosen_it()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var root = await ClaimedRootAsync(host);
        var child = await ClaimedChildAsync(host, root);

        await ExecuteAsync(host, "UPDATE platform.work_items SET routing='hosted_allowed' WHERE id=@id", ("id", child.Id.Value));
        (await CallsAsync(host, c => c.RoutingOfAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().Be(WorkRoutings.LocalOnly, "the root says local_only");

        await ExecuteAsync(host, "UPDATE platform.work_items SET routing='hosted_allowed' WHERE id=@id", ("id", root.Id.Value));
        (await CallsAsync(host, c => c.RoutingOfAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().Be(WorkRoutings.HostedAllowed);

        await ExecuteAsync(host, "UPDATE platform.work_items SET document_derived=true WHERE id=@id", ("id", root.Id.Value));
        (await CallsAsync(host, c => c.RoutingOfAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().Be(WorkRoutings.LocalOnly, "document content tightens the root");
    }

    [Fact]
    public async Task A_stale_cancelled_or_unknown_claim_has_no_routing_and_cannot_be_charged()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var root = await ClaimedRootAsync(host);

        (await CallsAsync(host, c => c.RoutingOfAsync(root.Id.Value, root.Generation + 1, CancellationToken.None))).Should().BeNull();
        (await CallsAsync(host, c => c.RoutingOfAsync(Guid.NewGuid(), 1, CancellationToken.None))).Should().BeNull();
        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation + 1, CancellationToken.None))).Should().BeFalse();

        await host.WithQueueAsync(q => q.CancelTreeAsync(root.Id.Value, CancellationToken.None));
        (await CallsAsync(host, c => c.RoutingOfAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeNull();
        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeFalse();
        (await ScalarAsync<int>(host, "SELECT model_calls_used FROM platform.work_budgets WHERE root_id=@id", ("id", root.Id.Value))).Should().Be(0);
    }

    [Fact]
    public async Task Each_call_is_charged_to_the_root_budget_and_the_call_over_the_limit_is_refused()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: b => b.ModelCalls = 3);
        var root = await ClaimedRootAsync(host);
        var child = await ClaimedChildAsync(host, root);

        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeTrue();
        (await CallsAsync(host, c => c.TryChargeCallAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().BeTrue("the part spends the budget of its root");
        (await CallsAsync(host, c => c.TryChargeCallAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().BeTrue();
        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeFalse();

        (await ScalarAsync<int>(host, "SELECT model_calls_used FROM platform.work_budgets WHERE root_id=@id", ("id", root.Id.Value))).Should().Be(3);
    }

    [Fact]
    public async Task Concurrent_calls_of_the_parts_are_admitted_up_to_exactly_the_limit()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: b => b.ModelCalls = 4);
        var root = await ClaimedRootAsync(host);

        var results = await Task.WhenAll(Enumerable.Range(0, 16).Select(_ =>
            CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))));

        results.Count(admitted => admitted).Should().Be(4);
        (await ScalarAsync<int>(host, "SELECT model_calls_used FROM platform.work_budgets WHERE root_id=@id", ("id", root.Id.Value))).Should().Be(4);
    }

    [Fact]
    public async Task Tokens_are_added_to_the_root_budget_never_past_the_limit_and_a_spent_token_budget_refuses_the_next_call()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: b => { b.ModelCalls = 10; b.Tokens = 15; });
        var root = await ClaimedRootAsync(host);

        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeTrue();
        await CallsAsync(host, async c => { await c.RecordTokensAsync(root.Id.Value, root.Generation, 10, CancellationToken.None); return true; });
        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeTrue("5 tokens remain");
        await CallsAsync(host, async c => { await c.RecordTokensAsync(root.Id.Value, root.Generation, 10, CancellationToken.None); return true; });

        (await ScalarAsync<int>(host, "SELECT tokens_used FROM platform.work_budgets WHERE root_id=@id", ("id", root.Id.Value))).Should().Be(15);
        (await CallsAsync(host, c => c.TryChargeCallAsync(root.Id.Value, root.Generation, CancellationToken.None))).Should().BeFalse();
    }

    [Fact]
    public async Task Document_passages_mark_the_root_and_only_for_a_live_claim()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var root = await ClaimedRootAsync(host);
        var child = await ClaimedChildAsync(host, root);

        (await CallsAsync(host, c => c.MarkDocumentDerivedAsync(child.Id.Value, child.Generation + 1, CancellationToken.None))).Should().BeFalse();
        (await ScalarAsync<bool>(host, "SELECT document_derived FROM platform.work_items WHERE id=@id", ("id", root.Id.Value))).Should().BeFalse();

        (await CallsAsync(host, c => c.MarkDocumentDerivedAsync(child.Id.Value, child.Generation, CancellationToken.None))).Should().BeTrue();
        (await ScalarAsync<bool>(host, "SELECT document_derived FROM platform.work_items WHERE id=@id", ("id", root.Id.Value))).Should().BeTrue();
    }
}
