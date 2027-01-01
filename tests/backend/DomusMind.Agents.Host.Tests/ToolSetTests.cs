using System.Diagnostics;
using System.Net;
using System.Text.Json;
using DomusMind.Agents.Contracts;
using FluentAssertions;

namespace DomusMind.Agents.Host.Tests;

/// <summary>
/// The typed tools of one run (ADR-0022 decisions 2, 6 and 8): only the granted tools exist, each with a short description,
/// each is a call to one agent endpoint of the core with the work token, and none carries identity.
/// </summary>
public sealed class ToolSetTests
{
    private static FakeCore Core(Func<RecordedCall, HttpResponseMessage> respond) => new(respond);

    private static HttpResponseMessage Empty(RecordedCall _) => FakeCore.Json(HttpStatusCode.OK, "{}");

    [Fact]
    public void The_tool_set_holds_only_the_granted_tools_each_with_a_short_one_line_description()
    {
        var owl = new ToolFixture(Core(Empty), "owl", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);
        var beaver = new ToolFixture(Core(Empty), "beaver", [ToolNames.SearchKnowledge]);

        owl.Functions.Select(f => f.Name).Should().BeEquivalentTo(ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult);
        beaver.Functions.Select(f => f.Name).Should().BeEquivalentTo(ToolNames.SearchKnowledge);
        foreach (var function in owl.Functions.Concat(beaver.Functions))
        {
            function.Description.Should().NotBeNullOrWhiteSpace();
            function.Description.Length.Should().BeLessThanOrEqualTo(140);
            function.Description.Should().NotContain("\n");
        }
    }

    [Fact]
    public void A_tool_the_core_did_not_grant_is_not_built_and_an_unknown_name_is_ignored()
    {
        var onlyAsk = new ToolFixture(Core(Empty), "owl", [ToolNames.AskSpecialist, "delete_everything"]);
        var none = new ToolFixture(Core(Empty), "owl", []);

        onlyAsk.Functions.Select(f => f.Name).Should().BeEquivalentTo(ToolNames.AskSpecialist);
        none.Functions.Should().BeEmpty();
    }

    [Fact]
    public async Task Search_knowledge_calls_the_agent_search_with_the_work_token_and_names_nobody()
    {
        var core = Core(call => FakeCore.Json(HttpStatusCode.OK,
            """{"meaningAvailable":true,"passages":[{"owningModule":"documents","sourceId":"boiler-contract","version":"v1","place":"page 1","text":"The boiler service contract renews every March.","score":0.9,"documentTitle":"Boiler service agreement [2026]","documentUrl":"/documents/8a155d15-4569-407a-9e82-c11b68089d31?revision=1&page=1"}]}"""));
        var tools = new ToolFixture(core, "beaver", [ToolNames.SearchKnowledge]);

        var answer = await tools.InvokeAsync(ToolNames.SearchKnowledge, ("query", "boiler contract"));

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Method.Should().Be(HttpMethod.Post);
        call.Path.Should().Be("/api/agent/knowledge/search");
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        call.Headers.Should().NotContain(h => h.StartsWith("X-", StringComparison.OrdinalIgnoreCase));
        using var body = JsonDocument.Parse(call.Body);
        body.RootElement.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Should().BeSubsetOf(["query", "limit"], "the tool never names a member, an agent or a scope");
        body.RootElement.GetProperty("query").GetString().Should().Be("boiler contract");
        answer.Should().Contain("renews every March").And.Contain(
            """[Boiler service agreement \[2026\], page 1](/documents/8a155d15-4569-407a-9e82-c11b68089d31?revision=1&page=1)""");
    }

    [Theory]
    [InlineData(false)]
    [InlineData(true)]
    public async Task Read_agenda_sends_one_day_and_explicit_owner_scope_and_returns_typed_evidence(bool mine)
    {
        const string planId = "7830f069-5ed0-46a1-9ae0-e83d3624add1";
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK,
            $$"""{"day":"2027-01-18","plans":[{"planId":"{{planId}}","title":"Shared appointment","date":"2027-01-18","time":"09:00:00"}],"truncated":false}"""));
        var tools = new ToolFixture(core, "elephant", [ToolNames.ReadAgenda]);
        var answer = await tools.InvokeAsync(ToolNames.ReadAgenda, ("day", "today"), ("mine", mine));

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Method.Should().Be(HttpMethod.Get);
        call.Path.Should().Be("/api/agent/agenda/read");
        call.Query.Should().Be(mine ? "?day=today&mine=true" : "?day=today");
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        call.Body.Should().BeEmpty();
        answer.Should().Contain(planId).And.Contain("Shared appointment").And.Contain("2027-01-18");
    }

    [Fact]
    public async Task Read_shopping_uses_only_the_work_token_and_returns_typed_shopping_items()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK,
            """{"lists":["Weekly shop"],"pending":[{"list":"Weekly shop","name":"Flour","quantity":"1 kg"}],"truncated":false}"""));
        var tools = new ToolFixture(core, "squirrel", [ToolNames.ReadShopping]);
        var answer = await tools.InvokeAsync(ToolNames.ReadShopping);

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Method.Should().Be(HttpMethod.Get);
        call.Path.Should().Be("/api/agent/shopping/read");
        call.Query.Should().BeEmpty();
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        call.Body.Should().BeEmpty();
        answer.Should().Contain("Weekly shop").And.Contain("Flour").And.Contain("1 kg");
    }

    [Fact]
    public async Task Read_home_calls_the_agent_home_read_with_the_work_token_and_names_nobody()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK,
            """{"outcome":"Available","reading":{"home":"Main house","room":"Kitchen","kind":"temperature","value":"21","unit":"C","source":"sensor.kitchen_temperature","observedAt":"2027-01-15T08:18:00+00:00","ageSeconds":2520},"reason":null,"homes":null}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadHome]);

        var answer = await tools.InvokeAsync(ToolNames.ReadHome, ("room", "Kitchen"), ("kind", "temperature"));

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Path.Should().Be("/api/agent/home/read");
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        using var body = JsonDocument.Parse(call.Body);
        body.RootElement.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Should().BeSubsetOf(["room", "kind", "home"], "the tool never names a member, a household or an agent");
        answer.Should().Contain("21 C").And.Contain("Main house").And.Contain("sensor.kitchen_temperature").And.Contain("42 minutes");
    }

    [Fact]
    public async Task Read_home_says_unknown_when_the_home_cannot_be_reached_and_never_guesses()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK, """{"outcome":"Unavailable","reading":null,"reason":"Unreachable","homes":null}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadHome]);

        var answer = await tools.InvokeAsync(ToolNames.ReadHome, ("room", "Home"), ("kind", "presence"));

        answer.Should().Contain("unknown").And.Contain("not nobody");
    }

    [Fact]
    public async Task Offer_home_action_prepares_the_action_and_tells_the_model_it_is_not_done()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK,
            """{"status":"Offered","description":"Turn off Living room light in Main house","code":"0123456789abcdef","expiresAt":"2027-01-15T09:10:00+00:00"}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.OfferHomeAction]);

        var answer = await tools.InvokeAsync(ToolNames.OfferHomeAction, ("room", "Living room"), ("kind", "light"), ("verb", "turn_off"));

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Path.Should().Be("/api/agent/home/offer");
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        using var body = JsonDocument.Parse(call.Body);
        body.RootElement.EnumerateObject().Select(p => p.Name.ToLowerInvariant()).Should().BeSubsetOf(["room", "kind", "verb", "home"]);
        answer.Should().Contain("not done").And.Contain("must confirm").And.Contain("cannot confirm");
        answer.Should().NotContain("0123456789abcdef", "the code is for the member's confirmation in Chats, not for the model");
    }

    [Fact]
    public async Task Search_knowledge_with_no_passage_says_nothing_was_found_and_never_hints_at_withheld_papers()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK, """{"meaningAvailable":true,"passages":[]}"""));
        var tools = new ToolFixture(core, "beaver", [ToolNames.SearchKnowledge]);

        var answer = await tools.InvokeAsync(ToolNames.SearchKnowledge, ("query", "passport"));

        answer.Should().Contain("Nothing was found");
        answer.ToLowerInvariant().Should().NotContain("withheld").And.NotContain("private").And.NotContain("not allowed").And.NotContain("permission");
    }

    [Fact]
    public async Task Ask_specialist_sends_an_idempotency_key_that_is_the_same_for_the_same_delegation()
    {
        var core = Core(call => FakeCore.Json(HttpStatusCode.OK, """{"key":"k","agent":"beaver","part":"part-1","status":"pending"}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);

        var first = await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find the boiler contract."));
        var again = await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find the boiler contract."));
        await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find the dishwasher warranty."));

        var bodies = core.Calls.Select(c => JsonDocument.Parse(c.Body).RootElement.Clone()).ToArray();
        core.Calls.Should().OnlyContain(c => c.Path == $"/api/agent/work/{ToolFixture.ItemId}/delegate" && c.Method == HttpMethod.Post && c.Bearer == ToolFixture.WorkToken);
        var keys = bodies.Select(b => b.GetProperty("key").GetString()!).ToArray();
        keys[0].Should().NotBeNullOrWhiteSpace().And.HaveLength(keys[0].Length);
        keys[0].Length.Should().BeLessThanOrEqualTo(100);
        keys[1].Should().Be(keys[0], "a repeated delegation must be the same delegation");
        keys[2].Should().NotBe(keys[0]);
        bodies[0].GetProperty("agent").GetString().Should().Be("beaver");
        bodies[0].GetProperty("question").GetString().Should().Be("Find the boiler contract.");
        first.Should().Contain(keys[0], "the answer to the model carries the key it must use to read the result");
        again.Should().Contain(keys[0]);
    }

    [Fact]
    public async Task Read_specialist_result_reads_by_key_and_returns_the_answer_of_a_completed_part()
    {
        var core = Core(call => FakeCore.Json(HttpStatusCode.OK,
            """{"key":"boiler","agent":"beaver","part":"part-1","status":"completed","answer":"The contract renews every March."}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);

        var answer = await tools.InvokeAsync(ToolNames.ReadSpecialistResult, ("key", "boiler"));

        var call = core.Calls.Should().ContainSingle().Subject;
        call.Method.Should().Be(HttpMethod.Get);
        call.Path.Should().Be($"/api/agent/work/{ToolFixture.ItemId}/delegations/boiler");
        call.Bearer.Should().Be(ToolFixture.WorkToken);
        answer.Should().Contain("beaver").And.Contain("The contract renews every March.");
    }

    [Fact]
    public async Task Owl_waits_for_a_pending_part_and_returns_it_when_it_completes()
    {
        var polls = 0;
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK, Interlocked.Increment(ref polls) < 3
            ? """{"key":"boiler","agent":"beaver","part":"part-1","status":"pending","answer":null}"""
            : """{"key":"boiler","agent":"beaver","part":"part-1","status":"completed","answer":"Renews in March."}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadSpecialistResult]);

        var answer = await tools.InvokeAsync(ToolNames.ReadSpecialistResult, ("key", "boiler"));

        polls.Should().Be(3);
        answer.Should().Contain("Renews in March.");
    }

    [Fact]
    public async Task Owl_stops_waiting_before_the_root_deadline_and_reports_the_part_as_missing()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK, """{"key":"boiler","agent":"beaver","part":"part-1","status":"pending","answer":null}"""));
        // The margins are seconds, not milliseconds, because a busy build machine can delay a poll by hundreds of milliseconds.
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadSpecialistResult], deadlineIn: TimeSpan.FromSeconds(5),
            configure: options => options.SpecialistWaitReserve = TimeSpan.FromSeconds(3));
        var deadline = tools.Claim.Item.DeadlineAt;

        var clock = Stopwatch.StartNew();
        var answer = await tools.InvokeAsync(ToolNames.ReadSpecialistResult, ("key", "boiler"));
        clock.Stop();

        DateTimeOffset.UtcNow.Should().BeBefore(deadline - tools.Options.SpecialistWaitReserve / 2, "the wait leaves the reserve for writing the answer");
        clock.Elapsed.Should().BeGreaterThan(TimeSpan.FromMilliseconds(300), "it did wait");
        core.Calls.Count.Should().BeGreaterThan(2, "it polled while waiting");
        answer.Should().Contain("missing").And.Contain("beaver");
        answer.Should().NotContain("completed");
    }

    [Fact]
    public async Task A_failed_part_is_reported_as_missing_without_its_text()
    {
        var core = Core(_ => FakeCore.Json(HttpStatusCode.OK, """{"key":"boiler","agent":"beaver","part":"part-1","status":"failed","answer":null}"""));
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadSpecialistResult]);

        var answer = await tools.InvokeAsync(ToolNames.ReadSpecialistResult, ("key", "boiler"));

        answer.Should().Contain("missing").And.Contain("beaver");
        core.Calls.Should().ContainSingle("a finished part is not polled again");
    }

    [Theory]
    [InlineData(HttpStatusCode.Conflict)]
    [InlineData(HttpStatusCode.Unauthorized)]
    [InlineData(HttpStatusCode.NotFound)]
    public async Task The_host_stops_the_run_when_the_core_refuses_the_claim(HttpStatusCode status)
    {
        var core = Core(_ => new HttpResponseMessage(status));
        var tools = new ToolFixture(core, "owl", [ToolNames.AskSpecialist, ToolNames.ReadSpecialistResult]);

        var act = () => tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find the boiler contract."));

        await act.Should().ThrowAsync<OperationCanceledException>("the run must end instead of telling the model about the error");
        tools.State.LeaseGone.Should().BeTrue();
        tools.Run.IsCancellationRequested.Should().BeTrue();
    }

    [Fact]
    public async Task A_refused_tool_or_an_exhausted_budget_is_a_plain_answer_to_the_model_and_does_not_stop_the_run()
    {
        var statuses = new Queue<HttpStatusCode>([HttpStatusCode.Forbidden, HttpStatusCode.TooManyRequests, HttpStatusCode.BadRequest]);
        var core = Core(_ => new HttpResponseMessage(statuses.Dequeue()));
        var tools = new ToolFixture(core, "owl", [ToolNames.AskSpecialist]);

        var forbidden = await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "squirrel"), ("question", "Plan meals."));
        var exhausted = await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find the boiler contract."));
        var invalid = await tools.InvokeAsync(ToolNames.AskSpecialist, ("agent", "beaver"), ("question", "Find it."), ("part", "Bad Label!"));

        forbidden.Should().Contain("not available");
        exhausted.Should().Contain("budget");
        invalid.Should().Contain("not accepted");
        tools.State.LeaseGone.Should().BeFalse();
        tools.Run.IsCancellationRequested.Should().BeFalse();
    }

    [Fact]
    public async Task An_unknown_delegation_key_is_a_plain_answer_to_the_model_and_does_not_stop_the_run()
    {
        var core = Core(_ => new HttpResponseMessage(HttpStatusCode.UnprocessableEntity));
        var tools = new ToolFixture(core, "owl", [ToolNames.ReadSpecialistResult]);

        var answer = await tools.InvokeAsync(ToolNames.ReadSpecialistResult, ("key", "made-up-key"));

        answer.Should().Contain("no such part");
        tools.State.LeaseGone.Should().BeFalse();
        tools.Run.IsCancellationRequested.Should().BeFalse();
    }
}
