using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Agents.Contracts;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Empty_and_blank_participants_schedule_only_the_requester()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        foreach (var participants in new[] { Array.Empty<string>(), new[] { " ", "" } })
        {
            model.UseTool(f, TelegramToolNames.OfferPlan, new
            {
                title = "Practice", date = h.Day, time = new TimeOnly(17, 0), participants
            });
            var update = 130 + model.Calls * 2;
            Assert.Contains("a tu Agenda", await Reply(h, "@fixture_bot Practice at 17:00", update));
            await ButtonReply(h, update + 1, "Añadir Practice");
        }
        var plans = await db.CalendarEvents.ToListAsync();
        Assert.Equal(2, plans.Count);
        Assert.All(plans, plan => Assert.Equal(f.ManagerPersonId, Assert.Single(plan.ParticipantIds).Value));
    }

    [Theory]
    [InlineData("recovery")]
    [InlineData("policy")]
    [InlineData("rejected")]
    [InlineData("unchanged")]
    [InlineData("legacy")]
    [InlineData("zone")]
    [InlineData("german")]
    public async Task A_private_plan_notifies_the_group_once_after_quiet_hours_without_group_action_consent(string change)
    {
        var notices = new PlanNoticeInbox();
        await using var scenario = await ShoppingScenario.CreateAsync(null, configure: services =>
        {
            new TelegramFixtureConversation().Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
            services.AddSingleton<DomusMind.Modules.Chats.Contracts.IChatPublications>(notices);
        }, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        await using var db = f.Open();
        var plan = Event("Practice", EventTime.Moment(h.Day, new(17, 0)), f);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        await using var noticeScope = f.Services.CreateAsyncScope();
        var queue = new ChatPlanNotices(db, f.Clock,
            noticeScope.ServiceProvider.GetRequiredService<DomusMind.Modules.Family.Contracts.IHouseholdReader>(),
            noticeScope.ServiceProvider.GetRequiredService<TelegramReadAuthority>());
        var group = await queue.GroupAsync(f.FamilyId, default);
        Assert.NotNull(group);
        await queue.QueueAsync(f.FamilyId, group, plan.Id.Value, default);
        if (change == "recovery")
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(61);
            await using var recovery = f.Services.CreateAsyncScope();
            var stream = recovery.ServiceProvider.GetRequiredService<TelegramStreamStore>();
            var lease = (await stream.AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
            f.Stream.Snapshot = new(true, lease.Epoch);
            await new TelegramAnswerHarness(f, lease).Process([]);
            await recovery.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
                .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);
            var recovered = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
            Assert.Equal("Verified", recovered.State);
            Assert.Equal(group.Generation, recovered.Generation);
            Assert.NotEqual(group.Epoch, recovered.EvidenceEpoch);
        }
        if (change == "legacy")
        {
            var digest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
                JsonSerializer.SerializeToUtf8Bytes(new { plan = plan.Id.Value, audience = group })));
            await db.Set<TelegramShoppingProposal>().ExecuteUpdateAsync(set => set.SetProperty(row => row.CodeDigest, digest));
        }
        if (change is "zone" or "german")
        {
            var family = await db.Families.SingleAsync();
            family.UpdateSettings(family.Name, change == "german" ? "de" : "es", family.FirstDayOfWeek,
                family.DateFormatPreference, f.Clock.Now.UtcDateTime, change == "zone" ? "Europe/Berlin" : "Europe/Madrid");
            await db.SaveFamiliesAsync();
        }
        if (change == "policy") await SetConsent(f, true);
        if (change == "rejected") f.Messages.Result = new("Rejected", "rate_limited", Retryable: true, RetryAfterSeconds: 60);
        await using var scope = f.Services.CreateAsyncScope();
        var worker = scope.ServiceProvider.GetRequiredService<TelegramReminders>();
        await worker.RunAsync(group.Id, default);
        Assert.Empty(f.Messages.Sent);
        f.Clock.Now = f.Clock.Now.AddHours(4);
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
        await worker.RunAsync(group.Id, default);
        await worker.RunAsync(group.Id, default);
        if (change == "zone")
        {
            Assert.Empty(f.Messages.Sent);
            var skipped = await db.Set<TelegramReminderRecord>().AsNoTracking().SingleAsync(row => row.PlanId == plan.Id.Value);
            Assert.Equal("Skipped", skipped.State);
            Assert.Equal("authorization_revoked", skipped.Reason);
            Assert.Single(notices.Received);
            return;
        }
        Assert.Contains("Practice", Assert.Single(f.Messages.Sent).Text);
        if (change == "german")
        {
            var text = Assert.Single(notices.Received).Text;
            Assert.Contains("Telegram", text);
            Assert.Contains("bestätigt", text);
            Assert.DoesNotContain("Confirmed", text);
            Assert.DoesNotContain("telegram_accepted", text);
        }
        if (change == "rejected")
        {
            var receipt = await db.Set<TelegramReminderRecord>().AsNoTracking().SingleAsync(row => row.PlanId == plan.Id.Value);
            Assert.Equal("Failed", receipt.State);
            Assert.Equal("rate_limited", receipt.Reason);
            var notice = Assert.Single(notices.Received);
            Assert.Equal((await db.Set<TelegramPairingRecord>().SingleAsync()).ManagerUserId, notice.RecipientUserId);
            Assert.Contains("Telegram", notice.Text);
            Assert.Contains("límite", notice.Text);
            Assert.DoesNotContain("rate_limited", notice.Text);
            Assert.DoesNotContain("Failed", notice.Text);
            Assert.DoesNotContain("Practice", notice.Text);
        }
    }

    [Theory]
    [InlineData(7)]
    [InlineData(17)]
    public async Task A_private_notice_waits_past_the_start_and_uses_the_household_language_and_date(int hour)
    {
        await using var scenario = await CreateAgendaScenarioAsync(new TelegramFixtureConversation());
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        await using var db = f.Open();
        var home = await db.Families.SingleAsync();
        home.UpdateSettings(home.Name, "de", home.FirstDayOfWeek, "yyyy-MM-dd", f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveFamiliesAsync();
        var plan = Event("Practice", EventTime.Moment(h.Day, new(hour, 30)), f);
        db.CalendarEvents.Add(plan);
        await db.SaveCalendarAsync();
        await using var noticeScope = f.Services.CreateAsyncScope();
        var queue = new ChatPlanNotices(db, f.Clock,
            noticeScope.ServiceProvider.GetRequiredService<DomusMind.Modules.Family.Contracts.IHouseholdReader>(),
            noticeScope.ServiceProvider.GetRequiredService<TelegramReadAuthority>());
        var group = (await queue.GroupAsync(f.FamilyId, default))!;
        await queue.QueueAsync(f.FamilyId, group, plan.Id.Value, default);
        await using var scope = f.Services.CreateAsyncScope();
        var worker = scope.ServiceProvider.GetRequiredService<TelegramReminders>();
        await worker.RunAsync(group.Id, default);
        Assert.Empty(f.Messages.Sent);
        f.Clock.Now = f.Clock.Now.AddHours(4);
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
        await worker.RunAsync(group.Id, default);
        await worker.RunAsync(group.Id, default);
        var text = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("Termin", text);
        Assert.Contains(h.Day.ToString("yyyy-MM-dd"), text);
    }

    [TelegramPostgreSqlFact]
    public async Task Stale_notices_release_the_batch_but_quiet_hours_preserve_a_future_notice()
    {
        await using var scenario = await CreateAgendaScenarioAsync(new TelegramFixtureConversation());
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        var revision = pairing.FamilyActionConsentRevision;
        var proposals = db.Set<TelegramShoppingProposal>();
        for (var index = 0; index <= 20; index++)
        {
            var plan = Event("Practice", EventTime.Moment(h.Day, new(index % 4 == 2 ? 8 : 17, 0)), f);
            if (index % 4 == 0 && index < 20) plan.Cancel();
            if (index % 4 != 1) db.CalendarEvents.Add(plan);
            proposals.Add(new TelegramShoppingProposal
            {
                Id = Guid.NewGuid(), OriginExecutionId = Guid.NewGuid(), CodeDigest = Guid.NewGuid().ToString("N"),
                FamilyId = f.FamilyId, PairingId = pairing.Id, PairingGeneration = pairing.Generation,
                CreatedPlanId = plan.Id.Value, PlanNoticeRevision = index % 4 == 3 ? revision - 1 : revision,
                ExpiresAtUtc = f.Clock.Now.UtcDateTime.AddSeconds(index)
            });
        }
        await db.SaveCalendarAsync();
        await db.SaveChangesAsync();
        await using var scope = f.Services.CreateAsyncScope();
        var notices = scope.ServiceProvider.GetRequiredService<TelegramReminders>();
        await notices.RunAsync(pairing.Id, default);
        Assert.Empty(f.Messages.Sent);
        f.Clock.Now = f.Clock.Now.AddHours(4);
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
        await notices.RunAsync(pairing.Id, default);
        await notices.RunAsync(pairing.Id, default);
        Assert.Empty(await proposals.AsNoTracking().Where(x => x.PlanNoticeRevision != null).ToListAsync());
        Assert.Contains("Practice", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task A_changed_participant_cannot_be_substituted_after_the_offer()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Dentist", date = h.Day, time = new TimeOnly(17, 0), participants = new[] { "Participant" }
        });
        Assert.Contains("Participant", await Reply(h, "@fixture_bot Dentist for Participant", 150));
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        var original = family.Members.Single(x => x.DisplayName == "Participant");
        family.UpdateMember(original.Id, MemberName.Create("Lee"), MemberRole.Adult, false, null, f.Clock.Now.UtcDateTime);
        family.AddMember(MemberId.New(), MemberName.Create("Participant"), MemberRole.Adult, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();

        Assert.Contains("No puedo confirmar", await ButtonReply(h, 151, "Añadir Dentist"));
        Assert.Empty(await db.CalendarEvents.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task A_child_cannot_offer_a_plan_for_someone_else()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        var child = family.Members.Single(x => x.DisplayName == "Participant");
        family.UpdateMember(child.Id, child.Name, MemberRole.Child, false, null, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Dentist", date = h.Day, time = new TimeOnly(17, 0), participants = new[] { "Manager" }
        });
        var id = await Accept(h, TelegramIngressPrivacyTests.Update("@fixture_bot Dentist for Manager",
            new[] { new { type = "mention", offset = 0, length = 12 } },
            updateId: 155, sent: f.Clock.Now.UtcDateTime, sender: TelegramDatabaseFixture.HumanId + 1), 155);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        Assert.Contains("Solo puedes", f.Messages.Sent.Last().Text);
        Assert.Empty(f.Messages.Keyboards);
        Assert.Empty(await db.CalendarEvents.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task An_adult_can_confirm_two_people_and_see_their_overlap_once()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        var child = family.AddMember(MemberId.New(), MemberName.Create("Mira"), MemberRole.Child, f.Clock.Now.UtcDateTime);
        var adult = family.Members.Single(m => m.DisplayName == "Participant");
        var meeting = Event("Meeting", EventTime.Range(h.Day, new(16, 0), h.Day, new(17, 30)), f);
        meeting.RemoveParticipant(MemberId.From(f.ManagerPersonId));
        meeting.AddParticipant(adult.Id);
        db.CalendarEvents.Add(meeting);
        await db.SaveFamiliesAsync();
        await db.SaveCalendarAsync();
        model.UseTool(f, TelegramToolNames.OfferPlan, new
        {
            title = "Dentist", date = h.Day, time = new TimeOnly(17, 0), participants = new[] { "Participant", "Mira" }
        });

        var request = await h.Mention("@fixture_bot Participant takes Mira to the dentist at 17:00", 160);
        Assert.True(await h.Produce(request), (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(x => x.Id == request)).Reason);
        await h.Deliver(request);
        var question = f.Messages.Sent.Last().Text;
        Assert.Contains("Participant", question);
        Assert.Contains("Mira", question);
        Assert.Contains("Meeting", question);
        Assert.Contains("17:30", question);
        Assert.Contains("Avisaré al grupo", question);
        Assert.Single(await db.CalendarEvents.ToListAsync());
        var tap = Press(f, 161, "Activar y añadir");
        var action = await Accept(h, tap, 161);
        Assert.True(await h.Produce(action));
        await h.Deliver(action);
        await h.Process([tap]);
        Assert.Contains("Plan creado", f.Messages.Sent.Last().Text);
        var count = f.Messages.Sent.Count;
        await using var scope = f.Services.CreateAsyncScope();
        var notices = scope.ServiceProvider.GetRequiredService<TelegramReminders>();
        var pairing = await db.Set<TelegramPairingRecord>().SingleAsync();
        await notices.RunAsync(pairing.Id, default);
        Assert.Equal(count, f.Messages.Sent.Count);
        f.Clock.Now = f.Clock.Now.AddHours(4);
        await db.Set<TelegramStreamRecord>().ExecuteUpdateAsync(set => set
            .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
            .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
        await notices.RunAsync(pairing.Id, default);
        await notices.RunAsync(pairing.Id, default);
        Assert.Equal(count + 1, f.Messages.Sent.Count);
        var receipt = f.Messages.Sent.Last().Text;
        Assert.Contains("Mira", receipt);
        Assert.Contains("Participant", receipt);
        var plan = await db.CalendarEvents.AsNoTracking().SingleAsync(p => p.Id != meeting.Id);
        Assert.Equal(2, plan.ParticipantIds.Count);
        Assert.Contains(child.Id, plan.ParticipantIds);
        Assert.Contains(adult.Id, plan.ParticipantIds);
    }

    [TelegramPostgreSqlFact]
    public async Task Unknown_and_ambiguous_names_need_clarification_before_any_offer()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        family.AddMember(MemberId.New(), MemberName.Create("Participant"), MemberRole.Adult, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        foreach (var name in new[] { "Lina", "Participant" })
        {
            model.UseTool(f, TelegramToolNames.OfferPlan, new
            {
                title = "Dentist", date = h.Day, time = new TimeOnly(17, 0), participants = new[] { name }
            });
            var question = await Reply(h, "@fixture_bot Dentist for " + name, 165 + model.Calls);
            Assert.Contains(name, question);
            Assert.Contains("?", question);
        }
        Assert.Empty(f.Messages.Keyboards);
        Assert.Empty(await db.Set<TelegramShoppingProposal>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task The_typed_tools_propose_a_point_plan_and_named_list_with_lost_commit_recovery()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        var lostCommit = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await CreateAgendaScenarioAsync(model, lostCommit);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        model.OfferPlan(f, "Ensayo", h.Day, new(20, 0));

        var explicitOffer = await Reply(h, "@fixture_bot Synthetic plan request", 170);
        Assert.Contains("20:00", explicitOffer);

        await using var db = f.Open();
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        var confirmation = Press(f, 171, "Activar y añadir");
        var repeated = Press(f, 172, "Activar y añadir");
        lostCommit.Arm();
        f.Messages.Result = new("Uncertain", "transport_unknown");
        var action = await Accept(h, confirmation, 171);
        Assert.True(await h.Produce(action));
        await h.Deliver(action);
        var confirmed = f.Messages.Sent.Last().Text;
        Assert.True(lostCommit.FaultOccurred);
        Assert.Contains("Añadí «Ensayo»", confirmed);
        var sent = f.Messages.Sent.Count;
        var receipt = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(row => row.UpdateId == 171);
        Assert.Equal("Uncertain", receipt.State);
        await h.Deliver(receipt.Id);
        Assert.Equal(sent, f.Messages.Sent.Count);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7002);
        await h.Process([confirmation, repeated]);
        var plan = Assert.Single(await db.CalendarEvents.AsNoTracking().ToListAsync());
        Assert.Equal(EventTimeKind.Moment, plan.Time.Kind);
        Assert.Null(plan.Time.EndTime);
        Assert.Null(plan.Time.EndDate);
        Assert.Equal(new TimeOnly(20, 0), plan.Time.Time);
        Assert.Equal(f.ManagerPersonId, Assert.Single(plan.ParticipantIds).Value);

        model.OfferShopping(f, "create", "Navidad");
        var shoppingOffer = await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 173);
        Assert.Contains("Navidad", shoppingOffer);
        Assert.Contains("He creado", await ButtonReply(h, 174, "Crear lista"));
        Assert.Contains("/lists/", f.Messages.Keyboards.Last().Buttons.Last().Url);
        var typoOffer = await Reply(h, "@fixture_bot CVrea una lsita de la comrpa para navbidad", 175);
        Assert.Contains("Navidad", typoOffer);
        Assert.Contains("He creado", await ButtonReply(h, 176, "Crear lista"));
        Assert.Contains("/lists/", f.Messages.Keyboards.Last().Buttons.Last().Url);
        Assert.Equal(2, await db.Lists.CountAsync());
        Assert.Equal(3, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_clarification_has_no_action_and_a_same_actor_continuation_reaches_the_model_verbatim()
    {
        var model = new TelegramFixtureConversation
        {
            Script = (_, _) => Task.FromResult<DomusMind.Modules.Platform.Contracts.TelegramPlanningReply?>(
                new("¿08:00 o 20:00?", [])),
        };
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7010);
        Assert.Contains("¿08:00 o 20:00?", await Reply(h, "@fixture_bot Synthetic ambiguous request", 180));
        Assert.Empty(f.Messages.Keyboards);
        var plain = TelegramIngressPrivacyTests.Update("20:00", updateId: 181, sent: f.Clock.Now.UtcDateTime);
        await h.Process([plain, ClockReply(f, 182, 7010, TelegramDatabaseFixture.HumanId + 1), ClockReply(f, 183, 7009)]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId >= 181));
        Assert.Single(f.Messages.Sent);

        model.OfferPlan(f, "Ensayo", h.Day, new(20, 0));
        var script = model.Script!;
        model.Script = (input, ct) =>
        {
            Assert.Equal("20:00", input.Text);
            return script(input, ct);
        };
        var id = await Accept(h, ClockReply(f, 184, 7010), 184);
        Assert.True(await h.Produce(id));
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7011);
        await h.Deliver(id);
        Assert.Contains("¿Añado «Ensayo»", f.Messages.Sent.Last().Text);
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        Assert.Equal(2, model.Calls);
        Assert.Contains("Añadí «Ensayo»", await ButtonReply(h, 186, "Activar y añadir"));
        Assert.Single(await db.CalendarEvents.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task A_model_change_claim_without_an_offer_tool_cannot_create_a_plan()
    {
        var model = new TelegramFixtureConversation
        {
            Script = (_, _) => Task.FromResult<DomusMind.Modules.Platform.Contracts.TelegramPlanningReply?>(
                new("I already scheduled the rehearsal at 08:00.", [])),
        };
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        await EnableAgendaActionsAsync(h.Fixture);
        await Reply(h, "@fixture_bot Synthetic ambiguous request", 180);
        Assert.Empty(h.Fixture.Messages.Keyboards);
        await using var db = h.Fixture.Open();
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        Assert.Empty(await db.Set<TelegramShoppingProposal>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Revocation_prevents_an_admitted_plan_confirmation_and_withholds_an_already_produced_receipt()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await CreateAgendaScenarioAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        await EnableAgendaActionsAsync(f);
        model.OfferPlan(f, "Ensayo", h.Day, new(20, 0));
        await Reply(h, "@fixture_bot Synthetic plan request", 190);
        var confirmation = await Accept(h, Press(f, 193, "Añadir Ensayo"), 193);
        await SetConsent(f, false);
        await using var db = f.Open();
        Assert.False(await h.Produce(confirmation));
        await h.Deliver(confirmation);
        Assert.Single(f.Messages.Sent);
        Assert.Empty(await db.CalendarEvents.ToListAsync());

        await SetConsent(f, true);
        await Reply(h, "@fixture_bot Synthetic plan request", 194);
        var written = await Accept(h, Press(f, 195, "Añadir Ensayo"), 195);
        Assert.True(await h.Produce(written));
        await SetConsent(f, false);
        await h.Deliver(written);
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.Single(await db.CalendarEvents.ToListAsync());
    }

    private sealed class PlanNoticeInbox : DomusMind.Modules.Chats.Contracts.IChatPublications
    {
        public List<DomusMind.Modules.Chats.Contracts.AgentNotice> Received { get; } = [];

        public Task<bool> HasNoticeAsync(Guid family, string key, CancellationToken ct) =>
            Task.FromResult(Received.Any(row => row.HouseholdId == family && row.DeliveryKey == key));

        public Task<DomusMind.Modules.Chats.Contracts.NoticeOutcome> PublishNoticeAsync(
            DomusMind.Modules.Chats.Contracts.AgentNotice notice, CancellationToken ct)
        {
            Received.Add(notice);
            return Task.FromResult(DomusMind.Modules.Chats.Contracts.NoticeOutcome.Delivered);
        }
    }

    private static Task<ShoppingScenario> CreateAgendaScenarioAsync(TelegramFixtureConversation model,
        Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? fault = null) =>
        ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, inference: true, readCapabilities: ["Agenda", "Lists"]);

    internal static async Task EnableAgendaActionsAsync(TelegramDatabaseFixture f, bool approve = true)
    {
        await using var db = f.Open();
        var home = await db.Families.SingleAsync(item => item.Id == FamilyId.From(f.FamilyId));
        home.UpdateSettings(home.Name, home.PrimaryLanguageCode, home.FirstDayOfWeek,
            home.DateFormatPreference, f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveCalendarAsync();
        if (approve) await SetConsent(f, true);
    }

    internal static JsonElement ClockReply(TelegramDatabaseFixture f, long update, long target,
        long sender = TelegramDatabaseFixture.HumanId, string text = "20:00") => JsonSerializer.SerializeToElement(new
    {
        update_id = update,
        message = new
        {
            message_id = update + 1000,
            date = f.Clock.Now.ToUnixTimeSeconds(),
            chat = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
            from = new { id = sender, is_bot = false },
            text,
            reply_to_message = new { message_id = target, from = new { id = TelegramDatabaseFixture.BotId, is_bot = true },
                text = "This quoted text is neither trusted nor forwarded to the planner." },
        },
    });
}
