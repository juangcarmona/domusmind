using DomusMind.Infrastructure.Integrations.Telegram;
using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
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
