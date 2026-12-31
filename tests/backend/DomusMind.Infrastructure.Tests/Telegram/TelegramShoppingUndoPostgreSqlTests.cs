using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Lists;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>Undo of a shopping request that the bot applied.</summary>
public sealed class TelegramShoppingUndoPostgreSqlTests
{
    private const string Undo = "Deshacer";
    private static readonly object[] Products = [new { name = "leche", quantity = "2 litros" }, new { name = "turrón" }];

    [TelegramPostgreSqlFact]
    public async Task Undo_takes_away_the_whole_request_and_leaves_what_was_there()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);

        var undone = await ButtonReply(h, 703, Undo);

        Assert.Equal("Deshecho. Ya no están en «Compra»:\n• «leche» · 2 litros\n• «turrón»", undone);
        Assert.Equal("pan", Assert.Single(await scenario.Items(list)).Name.Value);
        // The buttons of the message that was undone go away.
        await RetireAsync(f); await RetireAsync(f);
        Assert.Equal(2, f.Messages.RemovedKeyboards.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Undo_leaves_the_list_as_it_is_when_somebody_changed_one_of_the_products()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        var nougat = (await scenario.Items(list)).Single(item => item.Name.Value == "turrón").Id.Value;
        await f.Send(new ToggleListItem.Command(list, nougat, f.MemberId, Checked: true));
        await using var db = f.Open();
        var other = (await db.Families.Include(family => family.Members).SingleAsync(family => family.Id == DomusMind.Domain.Family.FamilyId.From(f.FamilyId)))
            .Members.Single(member => member.AuthUserId == f.MemberId);

        var refused = await ButtonReply(h, 703, Undo);

        Assert.Equal($"No he deshecho nada: {other.Name.Value} ha cambiado «turrón» después.", refused);
        var items = (await scenario.Items(list)).ToDictionary(item => item.Name.Value, item => item.Checked);
        Assert.Equal(3, items.Count);
        Assert.True(items["turrón"]);
        Assert.False(items["leche"]);
    }

    [TelegramPostgreSqlFact]
    public async Task Only_the_person_who_asked_undoes_and_only_once()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);

        await h.Process([Press(f, 703, Undo, sender: TelegramDatabaseFixture.HumanId + 1)]);
        Assert.Equal(3, (await scenario.Items(list)).Count);
        await h.Process([Press(f, 704, Undo), Press(f, 705, Undo)]);

        await using var db = f.Open();
        var admitted = await db.Set<TelegramExecutionRecord>().Where(row => row.UpdateId >= 703).OrderBy(row => row.UpdateId)
            .Select(row => new { row.Id, row.UpdateId }).ToListAsync();
        Assert.Equal([704L, 705L], admitted.Select(row => row.UpdateId));
        Assert.True(await h.Produce(admitted[0].Id));
        Assert.False(await h.Produce(admitted[1].Id));
        Assert.Single(await scenario.Items(list));
    }

    [TelegramPostgreSqlFact]
    public async Task Undo_of_a_purchase_unmarks_only_what_that_request_marked()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        var milk = (await scenario.Items(list)).Single(item => item.Name.Value == "leche").Id.Value;
        await f.Send(new ToggleListItem.Command(list, milk, f.MemberId, Checked: true));
        model.OfferShopping(f, "mark", "Compra", [new { name = "leche" }, new { name = "turrón" }], purchased: true);
        await Reply(h, "@fixture_bot Synthetic request", 710);
        await ButtonReply(h, 711, "Marcar comprados");

        Assert.Equal("Deshecho. Vuelven a estar pendientes en «Compra»:\n• «turrón»", await ButtonReply(h, 712, Undo));

        Assert.Equal("leche", Assert.Single(await scenario.Items(list), item => item.Checked).Name.Value);
    }

    [TelegramPostgreSqlFact]
    public async Task Undo_deletes_a_new_list_until_somebody_uses_it()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        await using var db = f.Open();
        await CreateAsync(720);
        Assert.Equal("Deshecho. He borrado la lista «Navidad».", await ButtonReply(h, 722, Undo));
        Assert.Empty(await db.Lists.AsNoTracking().ToListAsync());

        await CreateAsync(730);
        var used = Assert.Single(await db.Lists.AsNoTracking().ToListAsync()).Id.Value;
        await f.Send(new AddItemToList.Command(used, "velas", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        Assert.Contains("la lista «Navidad» ha cambiado después", await ButtonReply(h, 732, Undo));
        Assert.Single(await scenario.Items(used));

        async Task CreateAsync(long update)
        {
            model.OfferShopping(f, "create", "Navidad");
            await Reply(h, "@fixture_bot Synthetic request", update);
            await ButtonReply(h, update + 1, "Crear lista");
        }
    }

    [TelegramPostgreSqlFact]
    public async Task Undo_still_works_after_the_receiver_restarts()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var f = scenario.Answers.Fixture;
        var list = await AddedAsync(scenario, model);
        var press = Press(f, 703, Undo);
        f.Clock.Now = f.Clock.Now.AddHours(2);
        await using var restart = f.Services.CreateAsyncScope();
        var lease = (await restart.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        f.Stream.Snapshot = new(true, lease.Epoch);
        var successor = new TelegramAnswerHarness(f, lease);
        await successor.Process([]);
        await restart.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, lease.OwnerId, lease.Epoch, default);

        var id = await Accept(successor, press, 703);
        Assert.True(await successor.Produce(id));

        Assert.Equal("pan", Assert.Single(await scenario.Items(list)).Name.Value);
    }

    /// <summary>A list with bread, to which the bot adds milk and nougat.</summary>
    private static async Task<Guid> AddedAsync(ShoppingScenario scenario, TelegramFixtureConversation model)
    {
        var f = scenario.Answers.Fixture;
        var list = await scenario.AddList("Compra", "shopping");
        await f.Send(new AddItemToList.Command(list, "pan", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        model.OfferShopping(f, "add", "Compra", Products);
        await Reply(scenario.Answers, "@fixture_bot Synthetic request", 700);
        await ButtonReply(scenario.Answers, 701, "Añadir productos");
        Assert.Equal([Undo, "Abrir lista"], f.Messages.Keyboards.Last().Buttons.Select(button => button.Text));
        return list;
    }

    private static async Task RetireAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramKeyboardRetirement>().RetireOneAsync(default);
    }

    private static async Task<ShoppingScenario> OpenAsync(TelegramFixtureConversation model)
    {
        var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false, inference: true);
        await SetConsent(scenario.Answers.Fixture, true);
        return scenario;
    }
}
