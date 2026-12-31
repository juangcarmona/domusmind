using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Explicit_targets_keep_two_lists_separate_after_a_lost_commit_acknowledgement()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await OpenConversationAsync(model, fault);
        var h = scenario.Answers;
        var f = h.Fixture;
        var weekly = await scenario.AddList("Weekly", "shopping");
        var party = await scenario.AddList("Party", "shopping");

        model.OfferShopping(f, "add", "Weekly", [new { name = "Milk" }]);
        await Reply(h, "@fixture_bot Synthetic request", 440);
        var repeated = Press(f, 442, "Añadir productos");
        fault.Arm();
        Assert.Contains("Añadidos", await ButtonReply(h, 441, "Añadir productos"));
        Assert.True(fault.FaultOccurred);
        await h.Process([repeated]);

        model.OfferShopping(f, "add", "Party", [new { name = "Eggs" }]);
        await Reply(h, "@fixture_bot Synthetic followup", 443);
        await ButtonReply(h, 444, "Añadir productos");
        Assert.Equal("Milk", Assert.Single(await scenario.Items(weekly)).Name.Value);
        Assert.Equal("Eggs", Assert.Single(await scenario.Items(party)).Name.Value);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramOwlReceipt>().ToListAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task Revalidated_restart_rejects_old_buttons_and_archived_targets()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var list = await scenario.AddList("Navidad", "shopping");
        model.OfferShopping(f, "add", "Navidad", [new { name = "Milk" }]);
        await Reply(h, "@fixture_bot Synthetic request", 452);
        var old = Press(f, 453, "Añadir productos");
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var successor = await RecoverAsync(h);
        await successor.Process([old]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 453));
        Assert.Empty(await scenario.Items(list));
        Assert.Contains("Navidad", await Reply(successor, "@fixture_bot Synthetic followup", 454));
        await ButtonReply(successor, 455, "Cancelar");
        Assert.Empty(await scenario.Items(list));
        await f.Send(new ArchiveList.Command(list, f.ManagerId));
        Assert.Contains("No encuentro esa lista", await Reply(successor, "@fixture_bot Synthetic lookup", 456));
        Assert.Empty(await scenario.Items(list));
    }

    [TelegramPostgreSqlFact]
    public async Task Expired_offer_does_not_mutate_either_list_and_a_fresh_explicit_target_works()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var weekly = await scenario.AddList("Weekly", "shopping");
        var party = await scenario.AddList("Party", "shopping");
        model.OfferShopping(f, "add", "Weekly", [new { name = "Milk" }]);
        await Reply(h, "@fixture_bot Synthetic request", 460);
        var expired = Press(f, 464, "Añadir productos");
        await using var renewal = f.Services.CreateAsyncScope();
        var store = renewal.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        for (var tick = 0; tick < 22; tick++)
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(30);
            Assert.Equal(1, await store.RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
        }
        var late = await Accept(h, expired, 464);
        Assert.True(await h.Produce(late));
        await h.Deliver(late);
        Assert.Contains("ha caducado", f.Messages.Sent.Last().Text);
        Assert.Empty(await scenario.Items(weekly));
        Assert.Empty(await scenario.Items(party));

        model.OfferShopping(f, "add", "Party", [new { name = "Milk" }]);
        await Reply(h, "@fixture_bot Synthetic request", 465);
        await ButtonReply(h, 466, "Añadir productos");
        Assert.Single(await scenario.Items(party));
        Assert.Empty(await scenario.Items(weekly));
    }

    [TelegramPostgreSqlFact]
    public async Task Duplicate_title_choices_exclude_archived_lists_and_later_archive_withholds_markup()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var current = await scenario.AddList("Compra", "shopping");
        await scenario.AddList("COMPRA", "shopping");
        for (var index = 0; index < 4; index++)
            await f.Send(new ArchiveList.Command(await scenario.AddList("comPrA", "shopping"), f.ManagerId));
        model.OfferShopping(f, "add", "compra", [new { name = "Pan" }]);
        await Reply(h, "@fixture_bot Synthetic request", 530);
        var labels = f.Messages.Keyboards.Last().Buttons.Select(b => b.Text).ToArray();
        Assert.Equal(3, labels.Length);
        Assert.Contains(labels, label => label.EndsWith(". Compra", StringComparison.Ordinal));
        Assert.Contains(labels, label => label.EndsWith(". COMPRA", StringComparison.Ordinal));

        var next = await h.Mention("@fixture_bot Synthetic request", 531);
        Assert.True(await h.Produce(next));
        await f.Send(new ArchiveList.Command(current, f.ManagerId));
        var sent = f.Messages.Sent.Count;
        await h.Deliver(next);
        Assert.Equal(sent, f.Messages.Sent.Count);
        Assert.Equal("Cancelled", await scenario.State(next));
    }

    [TelegramPostgreSqlFact]
    public async Task A_web_created_list_can_be_read_and_a_case_collision_requires_a_button_choice()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var first = await f.Send(new CreateList.Command(f.FamilyId, "Navidad", "shopping", null, null, f.ManagerId));
        Assert.Contains("Navidad", await Reply(h, "/lists@fixture_bot", 550));
        var duplicate = await f.Send(new CreateList.Command(f.FamilyId, "NAVIDAD", "shopping", null, null, f.ManagerId));
        model.OfferShopping(f, "add", "navidad", [new { name = "Pan" }]);
        Assert.Contains("¿En qué lista", await Reply(h, "@fixture_bot Synthetic request", 551));
        var chooseUpper = Assert.Single(f.Messages.Keyboards.Last().Buttons, item => item.Text.EndsWith(". NAVIDAD"));
        Assert.Contains("NAVIDAD", await ButtonReply(h, 552, chooseUpper.Text));
        Assert.Empty(await scenario.Items(first.ListId));
        Assert.Empty(await scenario.Items(duplicate.ListId));
        await ButtonReply(h, 553, "Añadir productos");
        Assert.Empty(await scenario.Items(first.ListId));
        Assert.Equal("Pan", Assert.Single(await scenario.Items(duplicate.ListId)).Name.Value);
    }

    private static async Task<ShoppingScenario> OpenConversationAsync(TelegramFixtureConversation model,
        Microsoft.EntityFrameworkCore.Diagnostics.IInterceptor? fault = null)
    {
        var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, inference: true, readCapabilities: ["Agenda", "Lists"]);
        await EnableAgendaActionsAsync(scenario.Answers.Fixture);
        return scenario;
    }

    private static async Task<TelegramAnswerHarness> RecoverAsync(TelegramAnswerHarness previous)
    {
        var f = previous.Fixture;
        await using var scope = f.Services.CreateAsyncScope();
        var stream = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var next = (await stream.AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        Assert.True(next.Epoch > previous.Lease.Epoch);
        f.Stream.Snapshot = new(true, next.Epoch);
        var successor = new TelegramAnswerHarness(f, next);
        await successor.Process([]);
        await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, next.OwnerId, next.Epoch, default);
        return successor;
    }
}
