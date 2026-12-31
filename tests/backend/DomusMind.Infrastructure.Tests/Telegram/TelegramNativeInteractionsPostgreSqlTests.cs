using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramFamilyActionsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Exact_message_replies_and_callback_cancellation_do_not_accept_free_floating_or_wrong_actor_text()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Compra para Navidad"));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await SetConsent(f, true);

        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 210);
        var target = f.Messages.Keyboards.Last().MessageId;
        await h.Process([
            TelegramIngressPrivacyTests.Update("sí", updateId: 211, sent: f.Clock.Now.UtcDateTime),
            ClockReply(f, 212, target + 9, text: "sí"),
            ClockReply(f, 213, target, TelegramDatabaseFixture.HumanId + 1, "sí"),
            Press(f, 214, "Crear lista", messageId: target + 9),
            Press(f, 215, "Crear lista", date: 0),
            Press(f, 216, "Crear lista", isBot: true),
        ]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId >= 211));
        Assert.Equal(["callback-214", "callback-215", "callback-216"], f.Messages.AcknowledgedCallbacks.Order());

        await Accept(h, ClockReply(f, 217, target, text: "mejor otra"), 217);
        await Accept(h, ClockReply(f, 218, target, text: "sí"), 218);
        Assert.Empty(await db.Lists.ToListAsync());
        Assert.Contains("He creado", await ButtonReply(h, 219, "Crear lista"));
        Assert.Contains("Navidad", f.Messages.Sent.Last().Text);
        Assert.Equal("Abrir lista", Assert.Single(f.Messages.Keyboards.Last().Buttons).Text);
        f.Messages.LoseKeyboardEditAcknowledgement = true;
        await RetireAsync(f);
        await RetireAsync(f);
        Assert.Equal((TelegramDatabaseFixture.ChatId, target), Assert.Single(f.Messages.RemovedKeyboards));
        await h.Process([Press(f, 220, "Crear lista")]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 220));
        Assert.Single(await db.Lists.ToListAsync());

        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 221);
        Assert.Equal("Cancelado.", await ButtonReply(h, 222, "Cancelar"));
        await RetireAsync(f);
        Assert.Equal(2, f.Messages.RemovedKeyboards.Count);
        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 223);
        Assert.Equal("Cancelado.", await ButtonReply(h, 224, "Cancelar"));
        Assert.Single(await db.Lists.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Same_actor_reply_goes_to_the_model_and_only_the_button_confirms_the_plan()
    {
        var firstTurn = true;
        var planner = new FixturePlanner(input =>
        {
            if (!firstTurn) return new TelegramFamilyIntent.CreateSelfAgendaEvent("Ensayo", input.HouseholdDate!.Value, new(20, 0));
            firstTurn = false;
            return new TelegramFamilyIntent.ClarifyTime(new(8, 0), new(20, 0));
        });
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true,
            readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await EnableAgendaActionsAsync(f);

        f.Messages.Result = new("Confirmed", "telegram_accepted", 7010);
        var clarification = await Reply(h, "@fixture_bot Synthetic request", 230);
        Assert.Contains("08:00", clarification);
        Assert.Contains("20:00", clarification);
        const long target = 7010;
        var followup = await Accept(h, ClockReply(f, 231, target), 231);
        Assert.True(await h.Produce(followup));
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7011);
        await h.Deliver(followup);
        var proposal = f.Messages.Keyboards.Last();
        Assert.Equal("Añadir Ensayo", proposal.Buttons[0].Text);
        Assert.Equal("20:00", planner.Inputs[1].Text);
        await using var db = f.Open();
        Assert.Empty(await db.CalendarEvents.ToListAsync());
        Assert.Contains("Añadí «Ensayo»", await ButtonReply(h, 233, "Añadir Ensayo"));
        var button = Assert.Single(f.Messages.Keyboards.Last().Buttons);
        Assert.Equal("Abrir Agenda", button.Text);
        Assert.EndsWith($"/agenda?date={h.Day:yyyy-MM-dd}", button.Url);
        await RetireAsync(f);
        Assert.Equal(proposal.MessageId, f.Messages.RemovedKeyboards.Last().MessageId);
        var plan = Assert.Single(await db.CalendarEvents.ToListAsync());
        Assert.Equal(EventTimeKind.Moment, plan.Time.Kind);
        Assert.Equal(new TimeOnly(20, 0), plan.Time.Time);
    }

    [TelegramPostgreSqlFact]
    public async Task Expired_and_prior_epoch_buttons_cannot_write_after_receiver_revalidation()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Navidad"));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            planner.Register(services);
            services.AddScoped<ITelegramStreamEvidence>(provider => provider.GetRequiredService<TelegramStreamStore>());
        }, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await SetConsent(f, true);

        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 240);
        var expired = Press(f, 241, "Crear lista");
        for (var step = 0; step < 21; step++)
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(30);
            await using var renewal = f.Services.CreateAsyncScope();
            Assert.Equal(1, await renewal.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
        }
        var late = await Accept(h, expired, 241);
        Assert.True(await h.Produce(late));
        await h.Deliver(late);
        Assert.Contains("ha caducado", f.Messages.Sent.Last().Text);
        await RetireAsync(f);
        Assert.Single(f.Messages.RemovedKeyboards);

        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 242);
        var priorEpoch = Press(f, 243, "Crear lista");
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        await using var restart = f.Services.CreateAsyncScope();
        var store = restart.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var next = (await store.AcquireAsync(TelegramDatabaseFixture.BotId, Guid.NewGuid(), default))!;
        var successor = new TelegramAnswerHarness(f, next);
        await successor.Process([]);
        await restart.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, next.OwnerId, next.Epoch, default);
        await successor.Process([priorEpoch]);
        await using var db = f.Open();
        Assert.Equal(h.Lease.Epoch + 1, next.Epoch);
        Assert.Equal("Verified", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 243));
        Assert.Empty(await db.Lists.ToListAsync());
        Assert.Contains("callback-243", f.Messages.AcknowledgedCallbacks);
    }

    [TelegramPostgreSqlFact]
    public async Task Two_taps_admitted_before_production_commit_one_domain_write()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Navidad"));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await SetConsent(f, true);
        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 245);
        await h.Process([Press(f, 246, "Crear lista"), Press(f, 247, "Crear lista")]);
        await using var db = f.Open();
        var admitted = await db.Set<TelegramExecutionRecord>().Where(x => x.UpdateId > 245)
            .Select(x => x.Id).ToListAsync();
        Assert.Equal(2, admitted.Count);
        Assert.Single(await Task.WhenAll(admitted.Select(h.Produce)), produced => produced);
        Assert.Single(await db.Lists.ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Legacy_typed_code_does_not_confirm_a_new_button_offer()
    {
        var planner = new FixturePlanner(_ => new TelegramFamilyIntent.CreateShoppingList("Navidad"));
        await using var scenario = await ShoppingScenario.CreateAsync(configure: planner.Register, inference: true, readCapabilities: ["Agenda", "Lists"]);
        var h = scenario.Answers;
        var f = h.Fixture;
        planner.Fixture = f;
        await SetConsent(f, true);
        await Reply(h, "@fixture_bot crea una lista de la compra para Navidad", 250);

        // Model the digest left by the former message that displayed a typed code.
        const string legacy = "0123456789ABCDEF";
        await using var db = f.Open();
        var proposal = await db.Set<TelegramShoppingProposal>().SingleAsync();
        proposal.CodeDigest = Convert.ToHexString(System.Security.Cryptography.SHA256.HashData(
            System.Text.Encoding.UTF8.GetBytes(legacy)));
        await db.SaveChangesAsync();

        await db.SaveCalendarAsync();
        var command = $"@fixture_bot confirma acción {legacy}";
        await Accept(h, scenario.Update(command, 251), 251);
        Assert.Empty(await db.Lists.ToListAsync());
        Assert.Contains("He creado", await ButtonReply(h, 252, "Crear lista"));
        Assert.Single(await db.Lists.ToListAsync());
    }

    private static async Task RetireAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramKeyboardRetirement>().RetireOneAsync(default);
    }
}
