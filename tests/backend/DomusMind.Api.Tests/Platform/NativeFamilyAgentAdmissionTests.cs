using DomusMind.Modules.Platform.Requests;
using System.Net;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Queue;
using FluentAssertions;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Api.Tests.Platform.TriggerTestSupport;

namespace DomusMind.Api.Tests.Platform;

public sealed class NativeFamilyAgentAdmissionTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    [Fact]
    public async Task Internal_revocation_cancels_the_claim_and_blocks_only_the_selected_household()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        using var accepted = await SubmitAsync(host, AgentApiHost.Alice, "beaver");
        accepted.StatusCode.Should().Be(HttpStatusCode.Accepted);
        var claim = await host.ClaimAsync();
        claim.Should().NotBeNull();

        await SetDisabledAsync(host, "beaver", true);

        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim!.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("Late answer")));
        complete.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var receipt = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            accepted.Headers.Location!.ToString(), AgentApiHost.Alice));
        using var details = JsonDocument.Parse(await receipt.Content.ReadAsStringAsync());
        details.RootElement.GetProperty("status").GetString().Should().Be("cancelled");

        using var sameFamily = await SubmitAsync(host, AgentApiHost.Brian, "beaver");
        using var otherAgent = await SubmitAsync(host, AgentApiHost.Brian, "owl");
        using var otherFamily = await SubmitAsync(host, AgentApiHost.Carol, "beaver");
        sameFamily.StatusCode.Should().Be(HttpStatusCode.Conflict);
        otherAgent.StatusCode.Should().Be(HttpStatusCode.Accepted);
        otherFamily.StatusCode.Should().Be(HttpStatusCode.Accepted);

        await SetDisabledAsync(host, "beaver", false);

        using var fresh = await SubmitAsync(host, AgentApiHost.Alice, "beaver");
        fresh.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var oldReceipt = await host.Client.SendAsync(host.AsMember(HttpMethod.Get,
            accepted.Headers.Location!.ToString(), AgentApiHost.Alice));
        using var oldDetails = JsonDocument.Parse(await oldReceipt.Content.ReadAsStringAsync());
        oldDetails.RootElement.GetProperty("status").GetString().Should().Be("cancelled");
    }

    [Fact]
    public async Task Revoking_owl_blocks_direct_specialist_requests_for_that_household()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        await SetDisabledAsync(host, "owl", true);

        using var owl = await SubmitAsync(host, AgentApiHost.Alice, "owl");
        using var beaver = await SubmitAsync(host, AgentApiHost.Brian, "beaver");
        using var otherFamily = await SubmitAsync(host, AgentApiHost.Carol, "owl");
        owl.StatusCode.Should().Be(HttpStatusCode.Conflict);
        beaver.StatusCode.Should().Be(HttpStatusCode.Conflict);
        otherFamily.StatusCode.Should().Be(HttpStatusCode.Accepted);
    }

    [Fact]
    public async Task Revoking_a_specialist_fences_its_parts_while_owl_can_finish_its_existing_request()
    {
        await using var host = await AgentApiHost.StartAsync(database);
        await host.PostRequestAsync(AgentApiHost.Alice, "What do we know?");
        var root = (await host.ClaimAsync())!;

        using var first = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{root.Item.Id}/delegate", root.WorkToken, new DelegateWorkRequest("beaver", "Find the warranty", "first", null)));
        first.EnsureSuccessStatusCode();
        var child = (await host.ClaimAsync())!;
        child.Item.Agent.Should().Be("beaver");

        await SetDisabledAsync(host, "beaver", true);

        using var late = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{child.Item.Id}/complete", child.WorkToken, new CompleteWorkRequest("Too late")));
        late.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var retry = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{root.Item.Id}/delegate", root.WorkToken, new DelegateWorkRequest("beaver", "Find the receipt", "second", null)));
        retry.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var finish = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{root.Item.Id}/complete", root.WorkToken, new CompleteWorkRequest("Beaver is unavailable.")));
        finish.EnsureSuccessStatusCode();
    }

    [Fact]
    public async Task Internal_revocation_blocks_telegram_planning_and_refuses_a_late_answer()
    {
        await using var host = await AgentApiHost.StartAsync(database,
            settings: new() { ["Telegram:NativePlanningEnabled"] = "true" },
            configureServices: services => services.AddSingleton<ITelegramPlanningAuthority, PlanningAuthority>());
        await using var scope = host.Services.CreateAsyncScope();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(15));
        var planner = scope.ServiceProvider.GetRequiredService<ITelegramPlanningWork>();
        var input = new TelegramPlanningInput(new(Guid.NewGuid(), AgentApiHost.Household, Guid.NewGuid()),
            "Una petición del hogar", DateTimeOffset.UtcNow, "Europe/Madrid", "es", "Fixture");

        var pending = planner.InterpretAsync(input, limit.Token);
        var claim = await host.ClaimAsync(waitSeconds: 5);
        claim.Should().NotBeNull();
        claim!.Item.Kind.Should().Be(TelegramPlanningWork.Kind);
        claim.AllowedTools.Should().BeEmpty();
        using var data = JsonDocument.Parse(claim.Item.Input);
        data.RootElement.GetProperty("text").GetString().Should().Be(input.Text);
        data.RootElement.GetProperty("language").GetString().Should().Be("es");

        await SetDisabledAsync(host, "owl", true);
        using var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("Late plan")));
        response.StatusCode.Should().Be(HttpStatusCode.Conflict);

        await limit.CancelAsync();
        Func<Task> waiting = async () => await pending;
        await waiting.Should().ThrowAsync<OperationCanceledException>();
        (await planner.InterpretAsync(input, CancellationToken.None)).Should().BeNull();
    }

    [Fact]
    public async Task Internal_revocation_cancels_claimed_scheduled_work_and_skips_future_slots_without_reading()
    {
        var morning = new DateTimeOffset(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);
        var due = morning.AddHours(2).AddMinutes(1);
        var source = new FakeJobSource();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, source, morning);
        var trigger = await host.ReadyTriggerAsync(AgentApiHost.Alice);
        host.Clock!.SetUtcNow(due);
        await host.TickAsync();
        var claim = (await host.ClaimAsync())!;
        claim.Item.Kind.Should().Be("trigger-run");

        await SetDisabledAsync(host, "owl", true);
        using var late = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("Late summary")));
        late.StatusCode.Should().Be(HttpStatusCode.Conflict);

        await host.TickAsync();
        host.Clock.SetUtcNow(due.AddDays(1));
        await host.TickAsync();
        var occurrences = await host.OccurrencesAsync(AgentApiHost.Alice, trigger);
        occurrences.Should().HaveCount(2);
        occurrences.Select(row => row.GetProperty("status").GetString()).Should().OnlyContain(status => status == "did_not_run");
        occurrences.Select(row => row.GetProperty("cause").GetString()).Should().Contain("agent_stopped");
        source.Reads.Should().Be(1, "the only read occurred before household revocation");
    }

    [Fact]
    public async Task Internal_revocation_withholds_a_scheduled_draft_that_was_not_published()
    {
        var morning = new DateTimeOffset(2027, 1, 15, 6, 0, 0, TimeSpan.Zero);
        var sink = new FakeSink();
        await using var host = await TriggerEngineDriver.StartTriggerHostAsync(database, new FakeJobSource(), morning,
            configure: services => services.AddSingleton<IPublicationSink>(sink));
        var trigger = await host.ReadyTriggerAsync(AgentApiHost.Alice);
        await host.PostAsync($"/api/platform/triggers/{trigger}/grants", AgentApiHost.Alice, new { publication = true });
        host.Clock!.SetUtcNow(morning.AddHours(2).AddMinutes(1));
        await host.TickAsync();
        await host.AnswerNextAsync("The appointment moved to Monday.");
        await host.TickAsync();
        var occurrence = (await host.OccurrencesAsync(AgentApiHost.Alice, trigger)).Single().GetProperty("id").GetGuid();

        await SetDisabledAsync(host, "owl", true);

        using var response = await host.PostAsync($"/api/platform/triggers/occurrences/{occurrence}/publish", AgentApiHost.Alice);
        response.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        sink.Sends.Should().Be(0);
        (await host.OccurrencesAsync(AgentApiHost.Alice, trigger)).Single().GetProperty("delivery").GetString().Should().Be("none");
    }

    [Fact]
    public async Task Telegram_tools_reject_invalid_arguments_unknown_tools_and_calls_beyond_the_budget()
    {
        await using var host = await AgentApiHost.StartAsync(database, configureServices: services =>
        {
            services.AddSingleton<ITelegramPlanningAuthority, PlanningAuthority>();
            services.AddSingleton<ITelegramConversationTools, BoundedTelegramTools>();
        });
        await using var scope = host.Services.CreateAsyncScope();
        using var limit = new CancellationTokenSource(TimeSpan.FromSeconds(20));
        var planner = scope.ServiceProvider.GetRequiredService<ITelegramPlanningWork>();
        var pending = planner.InterpretAsync(new(new(Guid.NewGuid(), AgentApiHost.Household, Guid.NewGuid()),
            "Synthetic request", DateTimeOffset.UtcNow, "Europe/Madrid", "en", "Fixture"), limit.Token);
        var claim = await host.ClaimAsync(waitSeconds: 5);
        claim.Should().NotBeNull();
        claim!.AllowedTools.Should().Contain(ToolNames.ReadHome).And.NotContain(ToolNames.SearchKnowledge);
        var route = $"/api/agent/work/{claim.Item.Id}/telegram-tools";

        async Task<HttpStatusCode> Invoke(string name, object arguments)
        {
            using var response = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post, route,
                claim.WorkToken, new { name, arguments }), limit.Token);
            return response.StatusCode;
        }

        (await Invoke(ToolNames.SearchKnowledge, new { })).Should().Be(HttpStatusCode.Forbidden);
        (await Invoke(ToolNames.ReadHome, new { home = 1 })).Should().Be(HttpStatusCode.BadRequest);
        for (var call = 0; call < 14; call++)
            (await Invoke(ToolNames.ReadHome, new { home = "Fixture" })).Should().Be(HttpStatusCode.OK);
        (await Invoke(ToolNames.ReadHome, new { home = "Fixture" })).Should().Be(HttpStatusCode.TooManyRequests);
        using var outsideConversation = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/skills/owl/proposals", claim.WorkToken,
            new { format = "markdown", content = "Synthetic skill instructions.", summary = "Synthetic proposal." }), limit.Token);
        outsideConversation.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        using var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("No reading.")), limit.Token);
        completed.EnsureSuccessStatusCode();
        (await pending).Should().Be("No reading.");
    }

    private sealed class BoundedTelegramTools : ITelegramConversationTools
    {
        public Task<IReadOnlyList<string>> AllowedAsync(TelegramPlanningScope scope, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<string>>([ToolNames.ReadHome]);

        public Task<TelegramToolResult?> InvokeAsync(TelegramPlanningScope scope, string name, JsonElement arguments, CancellationToken ct) =>
            Task.FromResult(arguments.GetProperty("home").ValueKind == JsonValueKind.String
                ? new TelegramToolResult("Unavailable", null) : null);
    }

    private sealed class PlanningAuthority : ITelegramPlanningAuthority
    {
        public Task<Guid?> ResolveAsync(TelegramPlanningScope scope, CancellationToken cancellationToken) =>
            Task.FromResult<Guid?>(scope.HouseholdId == AgentApiHost.Household ? AgentApiHost.Alice : null);
    }

    private static Task<HttpResponseMessage> SubmitAsync(AgentApiHost host, Guid user, string agent) =>
        host.Client.SendAsync(host.AsMember(HttpMethod.Post, "/api/agent-requests", user, new
        {
            text = "Find a document", agent,
            childDisclosureRevision = user == AgentApiHost.Carol ? ChildChatDisclosure.For("en").Revision : null,
        }));

    private static async Task SetDisabledAsync(AgentApiHost host, string agent, bool disabled)
    {
        await using var scope = host.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<WorkQueue>()
            .SetNativeFamilyAgentsDisabledAsync(AgentApiHost.Household, [agent], disabled, AgentApiHost.Alice, CancellationToken.None);
    }
}
