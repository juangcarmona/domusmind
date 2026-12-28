using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Platform.Requests;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;

namespace DomusMind.Platform.Tests;

/// <summary>
/// ADR-0022 decision 5: the parts of a request are children of one work item with one shared budget. Delegation is
/// idempotent, depth is one, cancelling the root stops every part, and attribution stores who did what but no text.
/// </summary>
[Collection(PlatformCollection.Name)]
public sealed partial class WorkTreeTests(PlatformDatabase database)
{
    private static readonly Guid Alice = Guid.Parse("11111111-1111-1111-1111-111111111111");
    private static readonly Guid Household = Guid.Parse("aaaaaaaa-0000-0000-0000-000000000001");
    private const string Question = "Where is the passport kept?";
    private const string Answer = "In the blue folder on the second shelf";

    private static string Payload() =>
        $$"""{"text":"Find the passport and plan the renewal","requestedBy":"{{Alice}}","familyId":"{{Household}}"}""";

    private sealed class FakeUser(Guid? id) : ICurrentUser
    {
        public Guid? UserId => id;
        public string? Email => null;
        public bool IsAuthenticated => id is not null;
        public IReadOnlyCollection<string> Roles => [];
    }

    private static async Task<AgentPrincipal> PrincipalAsync(PlatformHarness host, WorkLease lease)
    {
        using var scope = host.Scope();
        var derived = await scope.ServiceProvider.GetRequiredService<IAgentAuthority>()
            .DeriveAsync(new WorkTokenSubject(lease.Id.Value, lease.Generation), CancellationToken.None);
        return derived.Principal ?? throw new InvalidOperationException($"No principal: {derived.Refusal}");
    }

    private static async Task<AgentRefusal?> RefusalAsync(PlatformHarness host, WorkLease lease)
    {
        using var scope = host.Scope();
        return (await scope.ServiceProvider.GetRequiredService<IAgentAuthority>()
            .DeriveAsync(new WorkTokenSubject(lease.Id.Value, lease.Generation), CancellationToken.None)).Refusal;
    }

    private static async Task<CallResult<DelegatedWorkResponse>> DelegateAsync(
        PlatformHarness host, AgentPrincipal principal, string key, string agent = "beaver", string? part = null)
    {
        using var scope = host.Scope();
        return await scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandHandler<DelegateWork.Command, CallResult<DelegatedWorkResponse>>>()
            .Handle(new DelegateWork.Command(principal, agent, Question, key, part), CancellationToken.None);
    }

    private static async Task<(WorkLease Root, AgentPrincipal Principal)> ClaimedRootAsync(PlatformHarness host)
    {
        await host.EnqueueAsync(deadlineIn: TimeSpan.FromHours(1), payload: Payload());
        var root = (await host.ClaimAsync())!;
        return (root, await PrincipalAsync(host, root));
    }

    private static async Task<List<object?[]>> RowsAsync(PlatformHarness host, string sql, params (string Name, object Value)[] parameters)
    {
        await using var connection = new NpgsqlConnection(host.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        foreach (var (name, value) in parameters) command.Parameters.AddWithValue(name, value);
        await using var reader = await command.ExecuteReaderAsync();
        var rows = new List<object?[]>();
        while (await reader.ReadAsync())
        {
            var row = new object?[reader.FieldCount];
            reader.GetValues(row!);
            rows.Add(row.Select(v => v is DBNull ? null : v).ToArray());
        }

        return rows;
    }

    private static async Task<T?> ScalarAsync<T>(PlatformHarness host, string sql, params (string Name, object Value)[] parameters) =>
        (T?)(await RowsAsync(host, sql, parameters)).SingleOrDefault()?[0];

    [Fact]
    public async Task The_migration_adds_the_tree_columns_budget_and_contribution_tables_and_the_model_has_no_pending_changes()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);

        var columns = (await RowsAsync(host, "SELECT column_name FROM information_schema.columns WHERE table_schema='platform' AND table_name='work_items'"))
            .Select(r => (string)r[0]!).ToArray();
        columns.Should().Contain(["parent_id", "root_id", "depth", "requester", "routing", "document_derived", "cancelled_at"]);
        var tables = (await RowsAsync(host, "SELECT table_name FROM information_schema.tables WHERE table_schema='platform'"))
            .Select(r => (string)r[0]!).ToArray();
        tables.Should().Contain(["work_budgets", "work_contributions"]);
        using var scope = host.Scope();
        scope.ServiceProvider.GetRequiredService<PlatformDbContext>().Database.HasPendingModelChanges().Should().BeFalse();
    }

    [Fact]
    public async Task A_root_starts_with_its_own_budget_row_and_is_its_own_root()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, _) = await ClaimedRootAsync(host);

        using var scope = host.Scope();
        var budget = await scope.ServiceProvider.GetRequiredService<WorkQueue>().GetBudgetAsync(root.Id.Value, CancellationToken.None);

        budget.Should().Be(new BudgetState(12, 0, 20000, 0, 2, 0));
        (await ScalarAsync<Guid>(host, "SELECT root_id FROM platform.work_items WHERE id=@id", ("id", root.Id.Value))).Should().Be(root.Id.Value);
        (await ScalarAsync<int>(host, "SELECT depth FROM platform.work_items WHERE id=@id", ("id", root.Id.Value))).Should().Be(0);
        (await ScalarAsync<Guid>(host, "SELECT requester FROM platform.work_items WHERE id=@id", ("id", root.Id.Value))).Should().Be(Alice);
    }

    [Fact]
    public async Task Concurrent_spends_of_the_last_calls_admit_exactly_the_limit()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: b => b.ModelCalls = 3);
        var (root, _) = await ClaimedRootAsync(host);

        var admitted = await Task.WhenAll(Enumerable.Range(0, 12).Select(async _ =>
        {
            using var scope = host.Scope();
            return await scope.ServiceProvider.GetRequiredService<WorkQueue>().TrySpendAsync(root.Id.Value, BudgetKind.ModelCalls, 1, CancellationToken.None);
        }));

        admitted.Count(a => a).Should().Be(3);
        using var read = host.Scope();
        (await read.ServiceProvider.GetRequiredService<WorkQueue>().GetBudgetAsync(root.Id.Value, CancellationToken.None))!.ModelCallsUsed.Should().Be(3);
    }

    [Fact]
    public async Task A_spend_larger_than_what_is_left_is_refused_and_changes_nothing()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true, budget: b => b.Tokens = 100);
        var (root, _) = await ClaimedRootAsync(host);
        using var scope = host.Scope();
        var queue = scope.ServiceProvider.GetRequiredService<WorkQueue>();

        (await queue.TrySpendAsync(root.Id.Value, BudgetKind.Tokens, 70, CancellationToken.None)).Should().BeTrue();
        (await queue.TrySpendAsync(root.Id.Value, BudgetKind.Tokens, 40, CancellationToken.None)).Should().BeFalse();
        (await queue.GetBudgetAsync(root.Id.Value, CancellationToken.None))!.TokensUsed.Should().Be(70);
    }

    [Fact]
    public async Task The_same_delegation_key_twice_yields_one_child_even_when_the_calls_overlap()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (_, principal) = await ClaimedRootAsync(host);

        var results = await Task.WhenAll(DelegateAsync(host, principal, "passport"), DelegateAsync(host, principal, "passport"));
        var again = await DelegateAsync(host, principal, "passport");

        new[] { results[0], results[1], again }.Should().OnlyContain(r => r.Status == CallStatus.Ok);
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_items WHERE parent_id=@id", ("id", principal.ItemId))).Should().Be(1);
        (await ScalarAsync<int>(host, "SELECT children_used FROM platform.work_budgets WHERE root_id=@id", ("id", principal.ItemId))).Should().Be(1);
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_contributions WHERE root_id=@id", ("id", principal.ItemId))).Should().Be(1);
    }

    [Fact]
    public async Task Delegation_beyond_the_children_limit_is_refused_as_exhausted()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (_, principal) = await ClaimedRootAsync(host);

        (await DelegateAsync(host, principal, "one")).Status.Should().Be(CallStatus.Ok);
        (await DelegateAsync(host, principal, "two")).Status.Should().Be(CallStatus.Ok);
        (await DelegateAsync(host, principal, "three")).Status.Should().Be(CallStatus.Exhausted);

        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_items WHERE parent_id=@id", ("id", principal.ItemId))).Should().Be(2);
    }

    [Fact]
    public async Task A_specialist_cannot_delegate_and_owl_cannot_delegate_to_itself()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (_, owl) = await ClaimedRootAsync(host);

        (await DelegateAsync(host, owl, "loop", agent: "owl")).Status.Should().Be(CallStatus.Forbidden);
        (await DelegateAsync(host, owl, "unknown", agent: "gandalf")).Status.Should().Be(CallStatus.Forbidden);
        (await DelegateAsync(host, owl, "passport")).Status.Should().Be(CallStatus.Ok);
        var child = (await host.ClaimAsync("host-2"))!;
        var beaver = await PrincipalAsync(host, child);

        (await DelegateAsync(host, beaver, "deeper")).Status.Should().Be(CallStatus.Forbidden);
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_items")).Should().Be(2);
    }

    [Fact]
    public async Task A_child_inherits_requester_audience_routing_and_document_mark_and_resolves_to_the_same_root()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await RowsAsync(host, "UPDATE platform.work_items SET routing='hosted_allowed', document_derived=true WHERE id=@id", ("id", root.Id.Value));

        (await DelegateAsync(host, owl, "passport", part: "documents")).Status.Should().Be(CallStatus.Ok);
        var child = (await host.ClaimAsync("host-2"))!;
        var beaver = await PrincipalAsync(host, child);

        beaver.Agent.Should().Be("beaver");
        beaver.MemberId.Should().Be(Alice);
        beaver.RootId.Should().Be(root.Id.Value);
        var row = (await RowsAsync(host,
            "SELECT parent_id, root_id, depth, requester, routing, document_derived, deadline_at, payload->>'familyId' FROM platform.work_items WHERE id=@id",
            ("id", child.Id.Value))).Single();
        row[0].Should().Be(root.Id.Value);
        row[1].Should().Be(root.Id.Value);
        row[2].Should().Be(1);
        row[3].Should().Be(Alice);
        row[4].Should().Be("hosted_allowed");
        row[5].Should().Be(true);
        row[7].Should().Be(Household.ToString("D"));
        new DateTimeOffset((DateTime)row[6]!).Should().Be(root.DeadlineAt, "the child shares the deadline of the request");
    }

    [Fact]
    public async Task Cancelling_the_root_cancels_queued_children_and_refuses_the_running_ones_and_the_root()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "running-part");
        await DelegateAsync(host, owl, "queued-part");
        var running = (await host.ClaimAsync("host-2"))!;
        var runningPrincipal = await PrincipalAsync(host, running);

        using (var scope = host.Scope())
        {
            var handler = ActivatorUtilities.CreateInstance<CancelWork.Handler>(scope.ServiceProvider, (ICurrentUser)new FakeUser(Alice));
            (await handler.Handle(new CancelWork.Command(root.Id.Value), CancellationToken.None)).Status.Should().Be(CallStatus.Ok);
            (await handler.Handle(new CancelWork.Command(root.Id.Value), CancellationToken.None)).Status.Should().Be(CallStatus.Ok, "cancelling twice changes nothing");
        }

        (await RefusalAsync(host, root)).Should().Be(AgentRefusal.Conflict);
        (await RefusalAsync(host, running)).Should().Be(AgentRefusal.Conflict);
        (await host.ClaimAsync("host-3")).Should().BeNull("a cancelled part is never claimed");
        (await RowsAsync(host, "SELECT status FROM platform.work_items WHERE parent_id=@id ORDER BY created_at", ("id", root.Id.Value)))
            .Select(r => r[0]).Should().Equal("claimed", "cancelled");
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_items WHERE cancelled_at IS NULL")).Should().Be(0);

        using var after = host.Scope();
        var complete = after.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandHandler<CompleteWork.Command, CallResult<bool>>>();
        (await complete.Handle(new CompleteWork.Command(runningPrincipal, Answer), CancellationToken.None)).Status.Should().Be(CallStatus.Conflict);
        (await DelegateAsync(host, owl, "late")).Status.Should().Be(CallStatus.Conflict);
    }

    [Fact]
    public async Task Another_member_and_an_unknown_request_cannot_cancel()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, _) = await ClaimedRootAsync(host);
        using var scope = host.Scope();
        var other = ActivatorUtilities.CreateInstance<CancelWork.Handler>(scope.ServiceProvider, (ICurrentUser)new FakeUser(Guid.NewGuid()));

        (await other.Handle(new CancelWork.Command(root.Id.Value), CancellationToken.None)).Status.Should().Be(CallStatus.NotFound);
        (await other.Handle(new CancelWork.Command(Guid.NewGuid()), CancellationToken.None)).Status.Should().Be(CallStatus.NotFound);
        (await ScalarAsync<long>(host, "SELECT count(*) FROM platform.work_items WHERE cancelled_at IS NOT NULL")).Should().Be(0);
    }

    [Fact]
    public async Task A_completed_part_is_read_by_its_key_and_hidden_once_the_request_is_cancelled()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "passport", part: "documents");
        async Task<CallResult<ChildResultResponse>> Read(string key)
        {
            using var scope = host.Scope();
            return await scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.IQueryHandler<ReadChildResult.Query, CallResult<ChildResultResponse>>>()
                .Handle(new ReadChildResult.Query(owl, key), CancellationToken.None);
        }

        var pending = await Read("passport");
        pending.Value!.Status.Should().Be(ContributionStatuses.Pending);
        pending.Value.Answer.Should().BeNull();
        (await Read("no-such-key")).Status.Should().Be(CallStatus.Unprocessable, "an unknown key is not a lost item");

        var child = (await host.ClaimAsync("host-2"))!;
        await host.WithQueueAsync(q => q.CompleteAsync(child.Id, child.Generation,
            DomusMind.Modules.Platform.Requests.AgentRequestPayload.Outcome(Answer, null, null), CancellationToken.None));
        var done = await Read("passport");
        done.Value!.Should().Be(new ChildResultResponse("passport", "beaver", "documents", ContributionStatuses.Completed, Answer));

        await host.WithQueueAsync(q => q.CancelTreeAsync(root.Id.Value, CancellationToken.None));
        (await Read("passport")).Status.Should().Be(CallStatus.Conflict, "a cancelled request shows no part");
    }

    [Fact]
    public async Task Contributions_name_agent_part_and_status_and_the_member_reads_them_with_the_request()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "passport", part: "documents");
        host.Fake!.Advance(TimeSpan.FromSeconds(1)); // two parts queued in the same instant are claimed in no fixed order
        await DelegateAsync(host, owl, "renewal");
        var first = (await host.ClaimAsync("host-2"))!;
        await host.WithQueueAsync(q => q.FailAsync(first.Id, first.Generation, AgentOutcomeCodes.ModelUnavailable, false, null, CancellationToken.None));

        using var scope = host.Scope();
        var handler = ActivatorUtilities.CreateInstance<GetAgentRequest.Handler>(scope.ServiceProvider, (ICurrentUser)new FakeUser(Alice), new HouseholdAccess());
        var response = (await handler.Handle(new GetAgentRequest.Query(root.Id.Value), CancellationToken.None)).Value!;

        response.Contributions.Should().BeEquivalentTo(
            [new AgentContribution("beaver", "documents", ContributionStatuses.Failed), new AgentContribution("beaver", "part-2", ContributionStatuses.Pending)],
            o => o.WithStrictOrdering());

        var afterLeaving = ActivatorUtilities.CreateInstance<GetAgentRequest.Handler>(scope.ServiceProvider,
            (ICurrentUser)new FakeUser(Alice), new HouseholdAccess(active: false));
        (await afterLeaving.Handle(new GetAgentRequest.Query(root.Id.Value), CancellationToken.None))
            .Status.Should().Be(CallStatus.NotFound);
    }

    [Fact]
    public async Task Contributions_store_no_request_or_answer_text()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (_, owl) = await ClaimedRootAsync(host);
        await DelegateAsync(host, owl, "passport", part: "documents");
        var child = (await host.ClaimAsync("host-2"))!;
        await host.WithQueueAsync(q => q.CompleteAsync(child.Id, child.Generation,
            DomusMind.Modules.Platform.Requests.AgentRequestPayload.Outcome(Answer, null, null), CancellationToken.None));

        var columns = (await RowsAsync(host, "SELECT column_name FROM information_schema.columns WHERE table_schema='platform' AND table_name='work_contributions'"))
            .Select(r => (string)r[0]!).ToArray();
        var stored = string.Join('\n', (await RowsAsync(host, "SELECT t::text FROM platform.work_contributions t")).Select(r => (string)r[0]!));

        columns.Should().BeEquivalentTo("id", "root_id", "child_id", "ordinal", "agent", "part", "created_at");
        stored.Should().NotContain("passport kept").And.NotContain("blue folder");
    }

    [Fact]
    public async Task Completing_the_root_of_a_cancelled_request_is_refused()
    {
        await using var host = await PlatformHarness.CreateAsync(database, fakeClock: true);
        var (root, owl) = await ClaimedRootAsync(host);
        await host.WithQueueAsync(q => q.CancelTreeAsync(root.Id.Value, CancellationToken.None));

        using var scope = host.Scope();
        var complete = scope.ServiceProvider.GetRequiredService<DomusMind.Application.Abstractions.Messaging.ICommandHandler<CompleteWork.Command, CallResult<bool>>>();

        (await complete.Handle(new CompleteWork.Command(owl, Answer), CancellationToken.None)).Status.Should().Be(CallStatus.Conflict);
        (await host.GetAsync(root.Id))!.Status.Should().NotBe(WorkStatus.Completed);
    }

    private sealed class HouseholdAccess(bool active = true) : IUserFamilyAccessReader
    {
        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken cancellationToken = default) =>
            Task.FromResult<Guid?>(active && userId == Alice ? Household : null);
    }
}
