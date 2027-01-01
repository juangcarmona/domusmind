using DomusMind.Domain.Family;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using DomusMind.Modules.Lists;
using DomusMind.Modules.Lists.Persistence;
using DomusMind.Agents.Contracts;
using DomusMind.Api.Controllers;
using DomusMind.Application.Abstractions.Messaging;
using DomusMind.Application.Abstractions.Security;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Platform.Agents;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Modules.Platform.Persistence;
using DomusMind.Modules.Platform.Queue;
using DomusMind.Modules.Removals.Contracts;
using FluentAssertions;
using Microsoft.AspNetCore.Antiforgery;
using Microsoft.AspNetCore.Builder;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using System.Net;
using System.Net.Http.Json;

namespace DomusMind.Api.Tests.Platform;

public sealed partial class PersonalAgentDraftTests(AgentApiDatabase database) : IClassFixture<AgentApiDatabase>
{
    private const string Route = "/api/agents/personal-drafts";

    [Fact]
    public async Task Personal_agenda_answer_is_hidden_after_the_creator_makes_the_list_private()
    {
        await using var host = await StartAsync(new Roster());
        await using var core = new DomusMind.Infrastructure.Persistence.DomusMindDbContext(
            new DbContextOptionsBuilder<DomusMind.Infrastructure.Persistence.DomusMindDbContext>().UseNpgsql(database.ConnectionString).Options);
        await core.Database.MigrateAsync();
        await DomusMind.Modules.Calendar.CalendarModule.MigrateCalendarAsync(host.Services, default);
        await ListsModule.MigrateListsAsync(host.Services, default);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<ListsDbContext>();
        var now = DateTime.UtcNow;
        var list = SharedList.Create(ListId.New(), FamilyId.From(AgentApiHost.Household), ListName.Create("Picnic"),
            ListKind.Create("general"), null, null, null, now, AgentApiHost.Alice);
        var item = list.AddItem(ListItemId.New(), ListItemName.Create("Apricots"), null, null, now);
        list.SetItemTemporal(item.Id, new DateOnly(2027, 1, 4), null, null, now);
        db.SharedLists.Add(list);
        await db.SaveChangesAsync();

        var owner = AgentApiHost.Brian;
        var created = await SendAsync(host, HttpMethod.Post, Route, owner,
            new { agentType = "elephant", purpose = "Read my Agenda." });
        var draft = (await created.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var path = $"/api/agents/personal/{draft.Id}";
        (await SendAsync(host, HttpMethod.Post, path + "/confirmation", owner,
            new ConfirmPersonalAgent(draft.Revision, true))).EnsureSuccessStatusCode();
        (await SendAsync(host, HttpMethod.Post, path + "/chat", owner,
            new NewPersonalAgentMessage("What is due?", Guid.NewGuid(), draft.Revision))).EnsureSuccessStatusCode();
        var claim = (await host.ClaimAsync())!;
        var read = await host.Client.SendAsync(host.WithBearer(HttpMethod.Get,
            "/api/agent/agenda/read?day=2027-01-04&mine=true", claim.WorkToken));
        (await read.Content.ReadAsStringAsync()).Should().Contain("Apricots");
        list.SetPrivacy(true, false);
        await db.SaveChangesAsync();
        var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{claim.Item.Id}/complete", claim.WorkToken, new CompleteWorkRequest("Picnic: Apricots")));
        complete.StatusCode.Should().Be(HttpStatusCode.OK);
        var response = await SendAsync(host, HttpMethod.Get, path + "/chat", owner);
        var view = (await response.Content.ReadFromJsonAsync<PersonalAgentChatView>())!;
        var turn = view.Turns.Single();
        turn.Status.Should().Be(WorkStatus.Completed);
        turn.Answer.Should().BeNull();
    }

    [Fact]
    public async Task An_owner_can_keep_the_type_name_and_set_independent_instructions_for_two_agents()
    {
        await using var host = await StartAsync(new Roster());
        var owner = AgentApiHost.Brian;
        using var first = await SendAsync(host, HttpMethod.Post, Route, owner,
            new { agentType = "elephant", purpose = "Help me manage the Agenda." });
        first.StatusCode.Should().Be(HttpStatusCode.Created);
        using var second = await SendAsync(host, HttpMethod.Post, Route, owner,
            new { agentType = "elephant", name = "Morning briefing", purpose = "Describe what each person has today." });
        second.StatusCode.Should().Be(HttpStatusCode.Created);

        var catalog = await ListAsync(host, owner);
        catalog.Types!.Single(type => type.Id == "elephant").Tools.Should().Equal(ToolNames.ReadAgenda);
        var definitions = catalog.Drafts;
        definitions.Should().Contain(draft => draft.Name == "Elephant" && draft.Purpose == "Help me manage the Agenda.");
        definitions.Should().Contain(draft => draft.Name == "Morning briefing" && draft.Purpose == "Describe what each person has today.");
        definitions.Select(draft => draft.Id).Distinct().Should().HaveCount(2);
        (await ListAsync(host, AgentApiHost.Alice)).Drafts.Should().BeEmpty();

        var coordination = definitions.Single(draft => draft.Name == "Elephant");
        using var edit = await SendAsync(host, HttpMethod.Put, $"{Route}/{coordination.Id}", owner,
            new { agentType = "elephant", purpose = "Help me check my schedule.", revision = coordination.Revision });
        edit.EnsureSuccessStatusCode();
        var revised = (await ListAsync(host, owner)).Drafts;
        revised.Single(draft => draft.Id == coordination.Id).Purpose.Should().Be("Help me check my schedule.");
        revised.Single(draft => draft.Name == "Morning briefing").Purpose.Should().Be("Describe what each person has today.");

        using var unsupported = await SendAsync(host, HttpMethod.Post, Route, owner,
            new { agentType = "unavailable-type", name = "Unknown", purpose = "Synthetic request." });
        unsupported.StatusCode.Should().Be(HttpStatusCode.BadRequest);
    }

    [Fact]
    public async Task A_typed_agenda_agent_claims_only_its_tool_and_losing_owner_access_revokes_it()
    {
        var roster = new Roster();
        await using var host = await StartAsync(roster);
        using var response = await SendAsync(host, HttpMethod.Post, Route, AgentApiHost.Brian,
            new { agentType = "elephant", purpose = "Read my Agenda." });
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var draft = (await response.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        var work = await EnqueuePersonalAsync(host, draft, active: true);

        var claim = await host.ClaimAsync();
        claim!.Item.Id.Should().Be(work.Value);
        claim.AllowedTools.Should().Equal(ToolNames.ReadAgenda);

        await using var scope = host.Services.CreateAsyncScope();
        var authority = scope.ServiceProvider.GetRequiredService<IAgentAuthority>();
        var subject = new WorkTokenSubject(work.Value, claim.Item.Generation);
        var live = await authority.DeriveAsync(subject, CancellationToken.None);
        live.Principal!.Tools.Should().Equal(ToolNames.ReadAgenda);

        roster.BrianLinked = false;
        (await authority.DeriveAsync(subject, CancellationToken.None)).Refusal.Should().Be(AgentRefusal.Forbidden);
    }

    [Fact]
    public async Task Browser_mutation_requires_the_same_origin_antiforgery_token()
    {
        await using var host = await StartAsync(new Roster(), bff: true);
        var origin = host.Client.BaseAddress!.GetLeftPart(UriPartial.Authority);
        var draft = new SavePersonalAgentDraft("Helper", "Private notes", null);
        using var rejected = host.AsMember(HttpMethod.Post, Route, AgentApiHost.Brian, draft);
        rejected.Headers.Add("Origin", origin);
        using var rejection = await host.Client.SendAsync(rejected);
        rejection.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        (await rejection.Content.ReadAsStringAsync()).Should().Contain("csrf_rejected");
        (await ListAsync(host, AgentApiHost.Brian)).Drafts.Should().BeEmpty();

        using var tokenRequest = host.AsMember(HttpMethod.Get, "/_test/csrf", AgentApiHost.Brian);
        using var token = await host.Client.SendAsync(tokenRequest);
        token.EnsureSuccessStatusCode();
        var requestToken = await token.Content.ReadAsStringAsync();
        var cookie = token.Headers.GetValues("Set-Cookie").Single().Split(';', 2)[0];
        using var accepted = host.AsMember(HttpMethod.Post, Route, AgentApiHost.Brian, draft);
        accepted.Headers.Add("Origin", origin);
        accepted.Headers.Add("X-CSRF-TOKEN", requestToken);
        accepted.Headers.Add("Cookie", cookie);
        using var response = await host.Client.SendAsync(accepted);
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        var created = (await response.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        using var cleanup = host.AsMember(HttpMethod.Delete, $"{Route}/{created.Id}?revision={created.Revision}", AgentApiHost.Brian);
        cleanup.Headers.Add("Origin", origin);
        cleanup.Headers.Add("X-CSRF-TOKEN", requestToken);
        cleanup.Headers.Add("Cookie", cookie);
        using var removed = await host.Client.SendAsync(cleanup);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
    }

    [Fact]
    public async Task Private_chat_requires_owner_confirmation_and_fences_old_or_removed_routes()
    {
        await using var host = await StartAsync(new Roster());
        var owner = AgentApiHost.Brian;
        var other = AgentApiHost.Alice;
        var draft = await CreateAsync(host, owner);
        var path = $"/api/agents/personal/{draft.Id}";
        var message = new NewPersonalAgentMessage("Help me organize notes", Guid.NewGuid(), draft.Revision);

        async Task ExpectAsync(HttpMethod method, string segment, Guid actor, HttpStatusCode expected, object? body = null)
        {
            using var response = await SendAsync(host, method, $"{path}/{segment}", actor, body);
            response.StatusCode.Should().Be(expected, await response.Content.ReadAsStringAsync());
        }

        (await ChatOptionsAsync(host, owner)).Should().BeEmpty();
        await ExpectAsync(HttpMethod.Get, "chat", other, HttpStatusCode.NotFound);
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.Conflict, message);
        await ExpectAsync(HttpMethod.Post, "confirmation", owner, HttpStatusCode.BadRequest, new ConfirmPersonalAgent(draft.Revision, false));
        await ExpectAsync(HttpMethod.Post, "confirmation", other, HttpStatusCode.NotFound, new ConfirmPersonalAgent(draft.Revision, true));
        await ExpectAsync(HttpMethod.Post, "confirmation", owner, HttpStatusCode.Conflict, new ConfirmPersonalAgent(Guid.NewGuid(), true));
        await ExpectAsync(HttpMethod.Post, "confirmation", owner, HttpStatusCode.NoContent, new ConfirmPersonalAgent(draft.Revision, true));
        (await ChatOptionsAsync(host, owner)).Should().ContainSingle()
            .Which.Should().Be(new PersonalAgentChatOption(draft.Id, draft.Name));
        (await ChatOptionsAsync(host, other)).Should().BeEmpty();
        using var rejectedPortrait = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", owner,
            new SavePersonalAgentDraft(draft.Name, draft.Purpose, draft.Revision, Portrait: "https://example.test/portrait.svg"));
        rejectedPortrait.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        using var changedPortrait = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", owner,
            new SavePersonalAgentDraft(draft.Name, draft.Purpose, draft.Revision, Portrait: "elephant"));
        changedPortrait.StatusCode.Should().Be(HttpStatusCode.OK);
        var decorated = (await changedPortrait.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
        decorated.Portrait.Should().Be("elephant");
        decorated.Revision.Should().Be(draft.Revision);
        decorated.Confirmed.Should().BeTrue();
        (await ListAsync(host, owner)).Drafts.Should().ContainSingle(item => item.Id == draft.Id && item.Portrait == "elephant");

        await ExpectAsync(HttpMethod.Post, "chat", other, HttpStatusCode.NotFound, message);
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.Conflict, message with { Revision = Guid.NewGuid() });
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.Accepted, message);
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.Accepted, message);
        using var conversation = await SendAsync(host, HttpMethod.Get, $"{path}/chat", owner);
        conversation.StatusCode.Should().Be(HttpStatusCode.OK, await conversation.Content.ReadAsStringAsync());
        conversation.Headers.CacheControl!.NoStore.Should().BeTrue();
        var view = (await conversation.Content.ReadFromJsonAsync<PersonalAgentChatView>())!;
        view.CanSend.Should().BeTrue();
        view.Portrait.Should().Be("elephant");
        view.Turns.Should().ContainSingle(turn => turn.Question == message.Text && turn.Status == "queued");

        var visibility = new PersonalAgentAvailability(draft.Revision, false);
        await ExpectAsync(HttpMethod.Put, "availability", other, HttpStatusCode.NotFound, visibility);
        await ExpectAsync(HttpMethod.Put, "availability", owner, HttpStatusCode.NoContent, visibility);
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.Conflict, message with { RequestId = Guid.NewGuid() });
        (await ChatOptionsAsync(host, owner)).Should().BeEmpty();
        using var paused = await SendAsync(host, HttpMethod.Get, $"{path}/chat", owner);
        var pausedView = (await paused.Content.ReadFromJsonAsync<PersonalAgentChatView>())!;
        pausedView.State.Should().Be("paused");
        pausedView.Turns.Should().ContainSingle(turn => turn.Status == "cancelled");
        await ExpectAsync(HttpMethod.Put, "availability", owner, HttpStatusCode.NoContent, visibility with { Enabled = true });

        using var removed = await SendAsync(host, HttpMethod.Delete, $"{Route}/{draft.Id}?revision={draft.Revision}", owner);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ChatOptionsAsync(host, owner)).Should().BeEmpty();
        await ExpectAsync(HttpMethod.Get, "chat", owner, HttpStatusCode.NotFound);
        await ExpectAsync(HttpMethod.Post, "chat", owner, HttpStatusCode.NotFound, message);
    }

    [Fact]
    public async Task Owner_edits_and_removes_a_private_draft_and_it_is_never_an_executable_agent()
    {
        var roster = new Roster();
        await using var host = await StartAsync(roster);
        using var anonymous = await host.Client.GetAsync(Route);
        anonymous.StatusCode.Should().Be(HttpStatusCode.Unauthorized);
        using var unlinked = await SendAsync(host, HttpMethod.Post, Route, AgentApiHost.Outsider,
            new SavePersonalAgentDraft("Helper", "Private notes", null));
        unlinked.StatusCode.Should().Be(HttpStatusCode.Forbidden);

        var draft = await CreateAsync(host, AgentApiHost.Brian);
        (await ListAsync(host, AgentApiHost.Alice)).Drafts.Should().NotContain(item => item.Id == draft.Id);
        using var otherWrite = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", AgentApiHost.Alice,
            new SavePersonalAgentDraft("Attempt", "Other person's draft", draft.Revision));
        otherWrite.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var changed = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", AgentApiHost.Brian,
            new SavePersonalAgentDraft("Reader", "Shorter notes", draft.Revision));
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        var revision = (await changed.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!.Revision;

        using var claim = await SendAsync(host, HttpMethod.Post, "/api/agent-requests", AgentApiHost.Brian,
            new { agent = draft.Id.ToString(), text = "Can't execute this draft" });
        claim.StatusCode.Should().Be(HttpStatusCode.BadRequest);

        using var stale = await SendAsync(host, HttpMethod.Delete, $"{Route}/{draft.Id}?revision={draft.Revision}", AgentApiHost.Brian);
        stale.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var removed = await SendAsync(host, HttpMethod.Delete, $"{Route}/{draft.Id}?revision={revision}", AgentApiHost.Brian);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ListAsync(host, AgentApiHost.Brian)).Drafts.Should().BeEmpty();
    }

    [Fact]
    public async Task A_manager_may_read_only_disclosed_child_drafts_and_visibility_ends_with_the_child_role()
    {
        var roster = new Roster { CarolRole = "Adult" };
        await using var host = await StartAsync(roster);
        var adult = await CreateAsync(host, AgentApiHost.Carol);
        roster.CarolRole = "Child";

        using var undisclosed = await SendAsync(host, HttpMethod.Post, Route, AgentApiHost.Carol,
            new SavePersonalAgentDraft("Helper", "School notes", null));
        undisclosed.StatusCode.Should().Be(HttpStatusCode.BadRequest);
        var child = await CreateAsync(host, AgentApiHost.Carol, acknowledge: true);
        var managerView = (await ListAsync(host, AgentApiHost.Alice)).Drafts.Should().ContainSingle().Subject;
        managerView.Id.Should().Be(child.Id);
        managerView.Id.Should().NotBe(adult.Id);
        managerView.CanEdit.Should().BeFalse();
        managerView.OwnerName.Should().Be("Carol");
        (await ListAsync(host, AgentApiHost.Brian)).Drafts.Should().BeEmpty();

        var route = $"/api/agents/personal/{child.Id}";
        using var activated = await SendAsync(host, HttpMethod.Post, $"{route}/confirmation", AgentApiHost.Carol,
            new ConfirmPersonalAgent(child.Revision, true));
        activated.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await ChatOptionsAsync(host, AgentApiHost.Carol)).Should().ContainSingle().Which.Id.Should().Be(child.Id);
        (await ChatOptionsAsync(host, AgentApiHost.Alice)).Should().BeEmpty();
        var childQuestion = new NewPersonalAgentMessage("Help with my timetable", Guid.NewGuid(), child.Revision);
        using var sent = await SendAsync(host, HttpMethod.Post, $"{route}/chat", AgentApiHost.Carol, childQuestion);
        sent.StatusCode.Should().Be(HttpStatusCode.Accepted);
        using var managerChat = await SendAsync(host, HttpMethod.Get, $"{route}/chat", AgentApiHost.Alice);
        managerChat.StatusCode.Should().Be(HttpStatusCode.OK);
        var disclosed = (await managerChat.Content.ReadFromJsonAsync<PersonalAgentChatView>())!;
        disclosed.CanSend.Should().BeFalse();
        disclosed.DisclosedToManagers.Should().BeFalse();
        disclosed.CanConfirm.Should().BeFalse();
        disclosed.CanSetAvailability.Should().BeTrue();
        disclosed.Turns.Should().ContainSingle(turn => turn.Question == childQuestion.Text);
        using var managerPortrait = await SendAsync(host, HttpMethod.Put, $"{Route}/{child.Id}", AgentApiHost.Alice,
            new SavePersonalAgentDraft(child.Name, child.Purpose, child.Revision, Portrait: "squirrel"));
        managerPortrait.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var managerSend = await SendAsync(host, HttpMethod.Post, $"{route}/chat", AgentApiHost.Alice, childQuestion);
        managerSend.StatusCode.Should().Be(HttpStatusCode.NotFound);

        using var managerDelete = await SendAsync(host, HttpMethod.Delete, $"{Route}/{child.Id}?revision={child.Revision}", AgentApiHost.Alice);
        managerDelete.StatusCode.Should().Be(HttpStatusCode.NotFound);
        roster.CarolRole = "Adult";
        (await ChatOptionsAsync(host, AgentApiHost.Carol)).Should().BeEmpty();
        using var formerAudience = await SendAsync(host, HttpMethod.Get, $"{route}/chat", AgentApiHost.Alice);
        formerAudience.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var formerChild = await SendAsync(host, HttpMethod.Get, $"{route}/chat", AgentApiHost.Carol);
        var formerChildView = (await formerChild.Content.ReadFromJsonAsync<PersonalAgentChatView>())!;
        formerChildView.State.Should().Be("role_changed");
        formerChildView.DisclosedToManagers.Should().BeFalse();
        formerChildView.CanSend.Should().BeFalse();
        (await ListAsync(host, AgentApiHost.Alice)).Drafts.Should().BeEmpty();
        (await ListAsync(host, AgentApiHost.Carol)).Drafts.Should().HaveCount(2);
    }

    [Fact]
    public async Task Exact_personal_revision_can_call_the_model_and_complete_but_has_no_tools_or_legacy_requester_grant()
    {
        var roster = new Roster();
        await using var host = await StartAsync(roster);
        var draft = await CreateAsync(host, AgentApiHost.Brian);
        var work = await EnqueuePersonalAsync(host, draft, active: true);

        var claim = await host.ClaimAsync();
        claim.Should().NotBeNull();
        claim!.Item.Id.Should().Be(work.Value);
        claim.Item.Agent.Should().Be(draft.Id.ToString("D"));
        claim.Item.Kind.Should().Be(PersonalAgentWork.Kind);
        claim.AllowedTools.Should().BeEmpty();
        claim.Item.Input.Should().Contain(draft.Purpose).And.NotContain(AgentApiHost.Brian.ToString("D"))
            .And.NotContain(AgentApiHost.Household.ToString("D"));

        await using var scope = host.Services.CreateAsyncScope();
        var tools = await scope.ServiceProvider.GetRequiredService<IAgentAuthority>()
            .DeriveAsync(new WorkTokenSubject(work.Value, claim.Item.Generation), CancellationToken.None);
        tools.Principal!.Tools.Should().BeEmpty();
        (await scope.ServiceProvider.GetRequiredService<IWorkRequesters>()
            .RequesterOfAsync(work.Value, claim.Item.Generation, CancellationToken.None)).Should().BeNull();
        var models = scope.ServiceProvider.GetRequiredService<IWorkModelCalls>();
        (await models.RoutingOfAsync(work.Value, claim.Item.Generation, CancellationToken.None)).Should().Be(WorkRouting.LocalOnly);
        (await models.TryChargeCallAsync(work.Value, claim.Item.Generation, CancellationToken.None)).Should().BeTrue();

        using var completed = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{work.Value}/complete", claim.WorkToken, new CompleteWorkRequest("Prepared your notes.")));
        completed.StatusCode.Should().Be(HttpStatusCode.OK);
    }

    [Fact]
    public async Task No_definition_is_released_without_activation_and_edit_or_lost_owner_link_revokes_a_live_claim()
    {
        var roster = new Roster();
        await using var host = await StartAsync(roster);
        var draft = await CreateAsync(host, AgentApiHost.Brian);
        await EnqueuePersonalAsync(host, draft, active: false);
        (await host.ClaimAsync()).Should().BeNull();

        var work = await EnqueuePersonalAsync(host, draft, active: true);
        var claim = await host.ClaimAsync();
        claim.Should().NotBeNull();
        roster.BrianLinked = false;
        await using var scope = host.Services.CreateAsyncScope();
        var models = scope.ServiceProvider.GetRequiredService<IWorkModelCalls>();
        (await models.TryChargeCallAsync(work.Value, claim!.Item.Generation, CancellationToken.None)).Should().BeFalse();

        roster.BrianLinked = true;
        using var changed = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", AgentApiHost.Brian,
            new SavePersonalAgentDraft("Reader", "Edited instructions", draft.Revision));
        changed.StatusCode.Should().Be(HttpStatusCode.OK);
        (await models.TryChargeCallAsync(work.Value, claim.Item.Generation, CancellationToken.None)).Should().BeFalse();
        using var complete = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{work.Value}/complete", claim.WorkToken, new CompleteWorkRequest("Late answer")));
        complete.StatusCode.Should().Be(HttpStatusCode.Forbidden);
    }

    [Fact]
    public async Task An_unavailable_removal_ledger_closes_definition_reads_edits_and_claims()
    {
        var ledger = new PersonalAgentTestLedger();
        await using var host = await StartAsync(new Roster(), ledger);
        var draft = await CreateAsync(host, AgentApiHost.Brian);
        await EnqueuePersonalAsync(host, draft, active: true);

        ledger.Available = false;
        using var list = await SendAsync(host, HttpMethod.Get, Route, AgentApiHost.Brian);
        list.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        using var update = await SendAsync(host, HttpMethod.Put, $"{Route}/{draft.Id}", AgentApiHost.Brian,
            new SavePersonalAgentDraft("Attempt", "Do not replace saved content", draft.Revision));
        update.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        using var removal = await SendAsync(host, HttpMethod.Delete, $"{Route}/{draft.Id}?revision={draft.Revision}", AgentApiHost.Brian);
        removal.StatusCode.Should().Be(HttpStatusCode.ServiceUnavailable);
        (await host.ClaimAsync()).Should().BeNull();

        ledger.Available = true;
        var preserved = (await ListAsync(host, AgentApiHost.Brian)).Drafts.Should().ContainSingle().Subject;
        preserved.Revision.Should().Be(draft.Revision);
    }

    [Fact]
    public async Task Startup_reconciliation_purges_a_retired_definition_restored_to_core()
    {
        await using var host = await StartAsync(new Roster());
        var saved = await CreateAsync(host, AgentApiHost.Brian);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var original = await db.PersonalAgentDrafts.AsNoTracking().SingleAsync(draft => draft.Id == saved.Id);
        using var removed = await SendAsync(host, HttpMethod.Delete, $"{Route}/{saved.Id}?revision={saved.Revision}", AgentApiHost.Brian);
        removed.StatusCode.Should().Be(HttpStatusCode.NoContent);

        db.PersonalAgentDrafts.Add(original);
        await db.SaveChangesAsync();
        var reconciliation = host.Services.GetServices<IHostedService>().OfType<PersonalAgentRetirementReconciliation>().Single();
        await reconciliation.StartAsync(CancellationToken.None);
        (await db.PersonalAgentDrafts.AsNoTracking().AnyAsync(draft => draft.Id == saved.Id)).Should().BeFalse();
    }

    [Fact]
    public async Task Stopping_Owl_alone_preserves_personal_work_but_explicit_household_stop_fences_it()
    {
        await using var host = await StartAsync(new Roster());
        var draft = await CreateAsync(host, AgentApiHost.Brian);
        var work = await EnqueuePersonalAsync(host, draft, active: true);
        var claim = await host.ClaimAsync();
        claim.Should().NotBeNull();
        var queued = await EnqueuePersonalAsync(host, draft, active: true);

        using var owl = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Brian,
            new SetHouseholdAgentAvailability.Command("owl", Enabled: false));
        owl.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await using var scope = host.Services.CreateAsyncScope();
        var models = scope.ServiceProvider.GetRequiredService<IWorkModelCalls>();
        (await models.TryChargeCallAsync(work.Value, claim!.Item.Generation, CancellationToken.None)).Should().BeTrue();

        using var all = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Brian,
            new SetHouseholdAgentAvailability.Command(null, Enabled: false, All: true));
        all.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var personalQueue = scope.ServiceProvider.GetRequiredService<WorkQueue>();
        (await personalQueue.GetAsync(queued, CancellationToken.None))!.Status.Should().Be(WorkStatus.Cancelled);
        (await personalQueue.GetAsync(work, CancellationToken.None))!.Status.Should().Be(WorkStatus.Cancelled);
        (await models.TryChargeCallAsync(work.Value, claim.Item.Generation, CancellationToken.None)).Should().BeFalse();
        using var late = await host.Client.SendAsync(host.WithBearer(HttpMethod.Post,
            $"/api/agent/work/{work.Value}/complete", claim.WorkToken, new CompleteWorkRequest("No late answer")));
        late.StatusCode.Should().Be(HttpStatusCode.Conflict);

        using var individualRestart = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(draft.Id, draft.Revision, Enabled: true));
        individualRestart.StatusCode.Should().Be(HttpStatusCode.Conflict);
        using var ordinaryRestart = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Brian,
            new SetHouseholdAgentAvailability.Command(null, Enabled: true, All: true));
        ordinaryRestart.StatusCode.Should().Be(HttpStatusCode.Forbidden);
        using var allRestart = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Alice,
            new SetHouseholdAgentAvailability.Command(null, Enabled: true, All: true));
        allRestart.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await host.ClaimAsync()).Should().BeNull();
        var fresh = await EnqueuePersonalAsync(host, draft, active: true);
        (await host.ClaimAsync())!.Item.Id.Should().Be(fresh.Value);
    }

    [Fact]
    public async Task Personal_pause_belongs_to_the_owner_or_current_child_manager_and_survives_household_restart()
    {
        await using var host = await StartAsync(new Roster());
        var adult = await CreateAsync(host, AgentApiHost.Brian);
        var child = await CreateAsync(host, AgentApiHost.Carol, acknowledge: true);
        var adultWork = await EnqueuePersonalAsync(host, adult, active: true);
        var childWork = await EnqueuePersonalAsync(host, child, active: true);

        using var managerOverAdult = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Alice,
            new SetPersonalAgentAvailability.Command(adult.Id, adult.Revision, Enabled: false));
        managerOverAdult.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var nonManagerOverChild = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(child.Id, child.Revision, Enabled: false));
        nonManagerOverChild.StatusCode.Should().Be(HttpStatusCode.NotFound);
        using var managerOverChild = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Alice,
            new SetPersonalAgentAvailability.Command(child.Id, child.Revision, Enabled: false));
        managerOverChild.StatusCode.Should().Be(HttpStatusCode.NoContent);
        (await host.ClaimAsync())!.Item.Id.Should().Be(adultWork.Value);
        using var ownerPause = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(adult.Id, adult.Revision, Enabled: false));
        ownerPause.StatusCode.Should().Be(HttpStatusCode.NoContent);

        using var all = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Alice,
            new SetHouseholdAgentAvailability.Command(null, Enabled: false, All: true));
        all.StatusCode.Should().Be(HttpStatusCode.NoContent);
        using var allRestart = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Alice,
            new SetHouseholdAgentAvailability.Command(null, Enabled: true, All: true));
        allRestart.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await EnqueuePersonalAsync(host, adult, active: true);
        (await host.ClaimAsync()).Should().BeNull();
        await using var scope = host.Services.CreateAsyncScope();
        (await scope.ServiceProvider.GetRequiredService<WorkQueue>().GetAsync(childWork, CancellationToken.None))!
            .Status.Should().Be(WorkStatus.Cancelled);
        using var ownerRestart = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(adult.Id, adult.Revision, Enabled: true));
        ownerRestart.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var fresh = await EnqueuePersonalAsync(host, adult, active: true);
        (await host.ClaimAsync())!.Item.Id.Should().Be(fresh.Value);
    }

    [Fact]
    public async Task Restored_Core_stop_flags_cannot_reauthorize_a_retired_personal_or_household_execution()
    {
        await using var host = await StartAsync(new Roster());
        var draft = await CreateAsync(host, AgentApiHost.Brian);
        await EnqueuePersonalAsync(host, draft, active: true);
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var prior = await db.PersonalAgentDrafts.AsNoTracking().SingleAsync(row => row.Id == draft.Id);
        var queue = scope.ServiceProvider.GetRequiredService<WorkQueue>();
        var firstHouseholdExecution = await queue.ReadOpenHouseholdExecutionAsync(AgentApiHost.Household, CancellationToken.None);

        using var paused = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(draft.Id, draft.Revision, Enabled: false));
        paused.StatusCode.Should().Be(HttpStatusCode.NoContent);

        // A prior Core restore brings back the old authorization, prior revision and open local flag.
        await db.PersonalAgentDrafts.Where(row => row.Id == draft.Id).ExecuteUpdateAsync(setters => setters
            .SetProperty(row => row.Paused, false));
        await EnqueuePersonalAsync(host, draft, active: true);
        (await host.ClaimAsync()).Should().BeNull();
        using var resumed = await SendAsync(host, HttpMethod.Post, "/fixture/personal-agents", AgentApiHost.Brian,
            new SetPersonalAgentAvailability.Command(draft.Id, draft.Revision, Enabled: true));
        resumed.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var current = await db.PersonalAgentDrafts.AsNoTracking().SingleAsync(row => row.Id == draft.Id);
        current.ExecutionAuthorizationId.Should().NotBeNull();
        current.ExecutionAuthorizationId!.Value.Should().NotBe(prior.ExecutionAuthorizationId!.Value);
        var resumedWork = await EnqueuePersonalAsync(host, draft, active: true);
        (await host.ClaimAsync())!.Item.Id.Should().Be(resumedWork.Value);

        using var all = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Brian,
            new SetHouseholdAgentAvailability.Command(null, Enabled: false, All: true));
        all.StatusCode.Should().Be(HttpStatusCode.NoContent);
        await db.Settings.Where(row => row.Key.StartsWith("personal-agent.household-")).ExecuteDeleteAsync();
        (await queue.ReadOpenHouseholdExecutionAsync(AgentApiHost.Household, CancellationToken.None)).Should().BeNull();
        await EnqueuePersonalAsync(host, draft, active: true);
        (await host.ClaimAsync()).Should().BeNull();

        using var restarted = await SendAsync(host, HttpMethod.Post, "/fixture/household-agents", AgentApiHost.Alice,
            new SetHouseholdAgentAvailability.Command(null, Enabled: true, All: true));
        restarted.StatusCode.Should().Be(HttpStatusCode.NoContent);
        var newHouseholdExecution = await queue.ReadOpenHouseholdExecutionAsync(AgentApiHost.Household, CancellationToken.None);
        newHouseholdExecution.Should().NotBeNull();
        newHouseholdExecution!.Value.Should().NotBe(firstHouseholdExecution!.Value);
        var fresh = await EnqueuePersonalAsync(host, draft, active: true);
        (await host.ClaimAsync())!.Item.Id.Should().Be(fresh.Value);
    }

    private static async Task<WorkItemId> EnqueuePersonalAsync(AgentApiHost host, PersonalAgentDraftView draft, bool active)
    {
        await using var scope = host.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<PlatformDbContext>();
        var stored = (await db.PersonalAgentDrafts.FindAsync(draft.Id))!;
        if (active)
        {
            stored.ActiveRevision = draft.Revision;
            stored.ExecutionAuthorizationId ??= Guid.NewGuid();
            await db.SaveChangesAsync();
        }

        var queue = scope.ServiceProvider.GetRequiredService<WorkQueue>();
        var householdExecution = await queue.ReadOpenHouseholdExecutionAsync(stored.HouseholdId, CancellationToken.None);
        var request = new PersonalAgentWorkAdmission.StoredRequest(
            draft.Id, draft.Revision, stored.HouseholdId, stored.MemberId, stored.OwnerAccountId, draft.Id,
            stored.ExecutionAuthorizationId ?? Guid.NewGuid(), householdExecution ?? stored.HouseholdId, "Help me organize notes");
        return await queue.EnqueueAsync(new EnqueueRequest(
            PersonalAgentWork.Kind, draft.Id.ToString("D"), PersonalAgentWorkAdmission.Write(request), Guid.NewGuid().ToString("N"),
            DateTimeOffset.UtcNow.AddMinutes(2), 1, Routing: WorkRouting.LocalOnly), CancellationToken.None);
    }

    private Task<AgentApiHost> StartAsync(Roster roster, PersonalAgentTestLedger? ledger = null, bool bff = false,
        Dictionary<string, string?>? settings = null, Action<IServiceCollection>? extraServices = null) => AgentApiHost.StartAsync(database,
        settings: new(settings ?? []) { ["Authentication:Mode"] = bff ? "oidc-bff" : "local-jwt" }, configureServices: services =>
    {
        services.AddSingleton<IUserFamilyAccessReader>(roster);
        services.AddSingleton<IHouseholdReader>(roster);
        services.AddSingleton<IRemovalLedger>(ledger ?? new PersonalAgentTestLedger());
        services.AddControllersWithViews().AddApplicationPart(typeof(PersonalAgentDraftsController).Assembly);
        services.AddAntiforgery(options => options.HeaderName = "X-CSRF-TOKEN");
        extraServices?.Invoke(services);
    }, configureApp: async app =>
    {
        await using var scope = app.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<PlatformDbContext>().PersonalAgentDrafts.ExecuteDeleteAsync();
        app.MapControllers();
        if (bff)
            app.MapGet("/_test/csrf", (HttpContext http, IAntiforgery antiforgery) =>
                Results.Text(antiforgery.GetAndStoreTokens(http).RequestToken!));
        app.MapPost("/fixture/personal-agents", async (SetPersonalAgentAvailability.Command command, ICommandDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.Dispatch(command, ct)).ToHttp(_ => Results.NoContent())).RequireAuthorization();
        app.MapPost("/fixture/household-agents", async (SetHouseholdAgentAvailability.Command command, ICommandDispatcher dispatcher, CancellationToken ct) =>
            (await dispatcher.Dispatch(command, ct)).ToHttp(_ => Results.NoContent())).RequireAuthorization();
    });


    private static async Task<PersonalAgentDraftView> CreateAsync(AgentApiHost host, Guid actor, bool acknowledge = false)
    {
        using var response = await SendAsync(host, HttpMethod.Post, Route, actor,
            new SavePersonalAgentDraft("Helper", "Organize private notes", null, acknowledge));
        response.StatusCode.Should().Be(HttpStatusCode.Created);
        return (await response.Content.ReadFromJsonAsync<PersonalAgentDraftView>())!;
    }

    private static async Task<PersonalAgentChatOption[]> ChatOptionsAsync(AgentApiHost host, Guid actor)
    {
        using var response = await SendAsync(host, HttpMethod.Get, "/api/agents/personal/chat-options", actor);
        response.StatusCode.Should().Be(HttpStatusCode.OK, await response.Content.ReadAsStringAsync());
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        return (await response.Content.ReadFromJsonAsync<PersonalAgentChatOption[]>())!;
    }

    private static async Task<PersonalAgentDraftList> ListAsync(AgentApiHost host, Guid actor)
    {
        using var response = await SendAsync(host, HttpMethod.Get, Route, actor);
        response.StatusCode.Should().Be(HttpStatusCode.OK);
        response.Headers.CacheControl!.NoStore.Should().BeTrue();
        return (await response.Content.ReadFromJsonAsync<PersonalAgentDraftList>())!;
    }

    private static async Task<HttpResponseMessage> SendAsync(AgentApiHost host, HttpMethod method, string route, Guid actor, object? body = null)
    {
        using var request = host.AsMember(method, route, actor, body);
        return await host.Client.SendAsync(request);
    }

    private sealed class Roster : IUserFamilyAccessReader, IHouseholdReader
    {
        private static readonly Guid CarolMember = Guid.NewGuid();
        public string CarolRole { get; set; } = "Child";
        public bool BrianLinked { get; set; } = true;

        private IReadOnlyList<HouseholdMember> Members => [
            new(AgentApiHost.Alice, "Alice", "Alice", AgentApiHost.Alice, "Adult", true),
            new(AgentApiHost.Brian, "Brian", "Brian", AgentApiHost.Brian, "Adult", false),
            new(CarolMember, "Carol", "Carol", AgentApiHost.Carol, CarolRole, false),
        ];

        public Task<Guid?> GetFamilyIdForUserAsync(Guid userId, CancellationToken ct = default) =>
            Task.FromResult<Guid?>((userId != AgentApiHost.Brian || BrianLinked) &&
                Members.Any(m => m.AuthUserId == userId) ? AgentApiHost.Household : null);

        public Task<IReadOnlyList<HouseholdMember>?> GetMembersAsync(Guid familyId, CancellationToken ct) =>
            Task.FromResult<IReadOnlyList<HouseholdMember>?>(familyId == AgentApiHost.Household ? Members : null);

        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid familyId, Guid userId, CancellationToken ct) =>
            Task.FromResult(familyId == AgentApiHost.Household ? Members.SingleOrDefault(m => m.AuthUserId == userId) : null);

        public Task<HouseholdMember?> FindMemberByAccountAsync(Guid userId, CancellationToken ct) =>
            FindMemberByAccountAsync(AgentApiHost.Household, userId, ct);

        public Task<HouseholdMember?> FindMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            Task.FromResult(familyId == AgentApiHost.Household ? Members.SingleOrDefault(m => m.Id == memberId) : null);

        public Task<HouseholdMember?> FindMemberAsync(Guid memberId, CancellationToken ct) => FindMemberAsync(AgentApiHost.Household, memberId, ct);

        public async Task<bool> HasMemberAsync(Guid familyId, Guid memberId, CancellationToken ct) =>
            await FindMemberAsync(familyId, memberId, ct) is not null;

        public Task<HouseholdSettings?> GetSettingsAsync(Guid familyId, CancellationToken ct) => Task.FromResult<HouseholdSettings?>(null);
    }
}
