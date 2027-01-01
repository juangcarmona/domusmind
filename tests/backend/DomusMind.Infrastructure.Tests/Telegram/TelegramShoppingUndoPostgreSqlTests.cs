using DomusMind.Agents.Contracts;
using DomusMind.Application.Abstractions.Notifications;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Lists;
using DomusMind.Domain.Family.ValueObjects;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>A small shopping change is applied when it is asked for, and undone with one button.</summary>
public sealed class TelegramShoppingUndoPostgreSqlTests
{
    private const string Undo = "Deshacer";
    private static readonly object[] Products = [new { name = "leche", quantity = "2 litros" }, new { name = "turrón" }];

    [TelegramPostgreSqlFact]
    public async Task Private_lists_block_a_pending_too_many_lists_reply()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var lists = new List<Guid>();
        for (var index = 0; index < 6; index++)
            lists.Add((await f.Send(new CreateList.Command(f.FamilyId, "Picnic", "shopping", null, null, f.ManagerId))).ListId);
        model.OfferShopping(f, "add", "Picnic", Products);
        var id = await h.Mention("@fixture_bot Synthetic request", 740);
        Assert.True(await h.Produce(id));
        foreach (var list in lists.Skip(1))
            await f.Send(new UpdateList.Command(list, null, null, false, null, false, null, null, false, f.ManagerId, true));
        await h.Deliver(id);
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Private_list_blocks_a_pending_too_many_products_reply()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var list = await CreateShoppingListAsync(f);
        for (var index = 0; index < 6; index++)
            await f.Send(new AddItemToList.Command(list, "peras", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        model.OfferShopping(f, "remove", "Compra", [new { name = "peras" }]);
        var id = await h.Mention("@fixture_bot Synthetic request", 740);
        await AssertNoDisclosureAfterPrivacyChangeAsync(h, list, id);
    }

    [TelegramPostgreSqlFact]
    public async Task Private_list_blocks_a_pending_undo_reply()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var h = scenario.Answers;
        var list = await CreateShoppingListAsync(h.Fixture);
        model.OfferShopping(h.Fixture, "add", "Compra", Products);
        await Reply(h, "@fixture_bot Synthetic request", 740);
        var id = await Accept(h, Press(h.Fixture, 741, Undo), 741);
        await AssertNoDisclosureAfterPrivacyChangeAsync(h, list, id);
        Assert.Empty(await scenario.Items(list));
    }

    [TelegramPostgreSqlFact]
    public async Task Private_list_blocks_a_pending_missing_product_reply()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var h = scenario.Answers;
        var list = await CreateShoppingListAsync(h.Fixture);
        model.OfferShopping(h.Fixture, "remove", "Compra", [new { name = "peras" }]);
        var id = await h.Mention("@fixture_bot Synthetic request", 740);
        await AssertNoDisclosureAfterPrivacyChangeAsync(h, list, id);
    }

    private static async Task<Guid> CreateShoppingListAsync(TelegramDatabaseFixture f) =>
        (await f.Send(new CreateList.Command(f.FamilyId, "Compra", "shopping", null, null, f.ManagerId))).ListId;

    private static async Task AssertNoDisclosureAfterPrivacyChangeAsync(TelegramAnswerHarness h, Guid list, Guid id)
    {
        var f = h.Fixture;
        Assert.True(await h.Produce(id));
        var count = f.Messages.Sent.Count;
        await f.Send(new UpdateList.Command(list, null, null, false, null, false, null, null, false, f.ManagerId, true));
        await h.Deliver(id);
        Assert.Equal(count, f.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Products_are_added_at_once_and_a_repeated_message_adds_nothing()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await scenario.AddList("Compra", "shopping");
        // The agent reads the list first. The change that follows makes that reading old, and the answer still arrives.
        model.Script = async (input, ct) =>
        {
            var read = await TelegramFixtureConversation.RunToolAsync(f, input, ToolNames.ReadShopping, new { }, null, null, ct);
            var change = await TelegramFixtureConversation.RunToolAsync(f, input, TelegramToolNames.OfferShopping,
                new { operation = "add", list = "Compra", items = Products }, null, null, ct);
            return new(change!.Plan, [], [.. read!.ToolEvidence!, .. change.ToolEvidence!]);
        };
        var request = scenario.Update("@fixture_bot añade 2 litros de leche y turrón", 740);

        var id = await Accept(h, request, 740);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        await h.Process([request]);

        Assert.Contains("Añadidos en «Compra»:\n• «leche» · 2 litros\n• «turrón»", Assert.Single(f.Messages.Sent).Text);
        Assert.Equal([Undo, "Abrir lista"], f.Messages.Keyboards.Last().Buttons.Select(button => button.Text));
        Assert.Equal([("leche", "2 litros"), ("turrón", null)], (await scenario.Items(list)).OrderBy(item => item.Order).Select(item => (item.Name.Value, item.Quantity)));
        await using var db = f.Open();
        Assert.Equal(1, await db.Set<TelegramShoppingProposal>().CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task An_open_list_is_told_about_each_change_after_it_is_saved()
    {
        var model = new TelegramFixtureConversation();
        var open = new OpenLists();
        await using var scenario = await OpenAsync(model, configure: services => services.AddSingleton<IListChangePublisher>(open));
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await scenario.AddList("Compra", "shopping");
        open.Seen = async id =>
        {
            await using var other = f.Open();
            return (await other.Lists.Include(row => row.Items).SingleAsync(row => row.Id == DomusMind.Domain.Lists.ListId.From(id))).Items.Count;
        };
        model.OfferShopping(f, "add", "Compra", Products);

        await Reply(h, "@fixture_bot Synthetic request", 780);
        await ButtonReply(h, 781, Undo);

        Assert.Equal([(list, 2), (list, 0)], open.Told);
    }

    /// <summary>What another connection reads at the moment in which the screens are told.</summary>
    private sealed class OpenLists : IListChangePublisher
    {
        public Func<Guid, Task<int>> Seen { get; set; } = null!;
        public List<(Guid, int)> Told { get; } = [];
        public void Publish(Guid listId) => Told.Add((listId, Task.Run(() => Seen(listId)).GetAwaiter().GetResult()));
    }

    [TelegramPostgreSqlFact]
    public async Task Products_that_come_from_the_messages_of_the_group_are_shown_first()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await scenario.AddList("Compra", "shopping");
        model.OfferShopping(f, "add", "Compra", Products);

        Assert.Contains("¿Añado a «Compra»?", await Reply(h, "@fixture_bot apunta eso en la compra", 750));
        Assert.Empty(await scenario.Items(list));
        await ButtonReply(h, 751, "Añadir productos");

        Assert.Equal(2, (await scenario.Items(list)).Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Choosing_the_list_is_the_only_question()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        Guid[] lists = [await scenario.AddList("Compra", "shopping"), await scenario.AddList("COMPRA", "shopping")];
        model.OfferShopping(f, "add", "compra", Products);

        Assert.Contains("¿En qué lista de compra?", await Reply(h, "@fixture_bot Synthetic request", 760));
        Assert.Contains("Añadidos en «Compra»", await ButtonReply(h, 761, f.Messages.Keyboards.Last().Buttons.Single(button => button.Text.EndsWith(". Compra", StringComparison.Ordinal)).Text));
        Assert.Equal(2, (await scenario.Items(lists[0])).Count);
        Assert.Contains("Deshecho", await ButtonReply(h, 762, Undo));

        Assert.Empty(await scenario.Items(lists[0]));
        Assert.Empty(await scenario.Items(lists[1]));
    }

    [TelegramPostgreSqlFact]
    public async Task A_change_whose_confirmation_the_database_loses_is_told_and_not_repeated()
    {
        var model = new TelegramFixtureConversation();
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await OpenAsync(model, fault);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await scenario.AddList("Compra", "shopping");
        model.OfferShopping(f, "add", "Compra", Products);
        fault.Arm();

        Assert.Contains("Añadidos en «Compra»", await Reply(h, "@fixture_bot Synthetic request", 770));

        Assert.True(fault.FaultOccurred);
        Assert.Equal(2, (await scenario.Items(list)).Count);
    }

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
        await RetireAsync(f);
        Assert.Single(f.Messages.RemovedKeyboards);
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

        Assert.Equal("Deshecho. Vuelven a estar pendientes en «Compra»:\n• «turrón»", await ButtonReply(h, 712, Undo));

        Assert.Equal("leche", Assert.Single(await scenario.Items(list), item => item.Checked).Name.Value);
    }

    [TelegramPostgreSqlFact]
    public async Task A_child_cannot_remove_a_mixed_batch_even_when_the_first_product_is_their_own()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await scenario.AddList("Compra", "shopping");
        await using var db = f.Open();
        var family = await db.Families.Include(x => x.Members).SingleAsync();
        var child = family.Members.Single(x => x.DisplayName == "Participant");
        family.UpdateMember(child.Id, child.Name, MemberRole.Child, false, null, f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        await f.Send(new AddItemToList.Command(list, "peras", null, null, child.Id.Value, f.MemberId, f.FamilyId));
        await f.Send(new AddItemToList.Command(list, "pan", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        model.OfferShopping(f, "remove", "Compra", [new { name = "peras" }, new { name = "pan" }]);
        var id = await Accept(h, TelegramIngressPrivacyTests.Update("@fixture_bot Remove pears and bread",
            new[] { new { type = "mention", offset = 0, length = 12 } },
            updateId: 789, sent: f.Clock.Now.UtcDateTime, sender: TelegramDatabaseFixture.HumanId + 1), 789);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        Assert.Contains("No tienes permiso", f.Messages.Sent.Last().Text);
        Assert.Equal(["peras", "pan"], (await scenario.Items(list)).OrderBy(item => item.Order).Select(item => item.Name.Value));
    }

    [TelegramPostgreSqlFact]
    public async Task A_removed_product_comes_back_with_everything_it_had()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        var milk = (await scenario.Items(list)).Single(item => item.Name.Value == "leche").Id.Value;
        await f.Send(new UpdateListItem.Command(list, milk, "leche", "2 litros", "sin lactosa", f.ManagerId));
        await f.Send(new SetItemImportance.Command(list, milk, true, f.ManagerId));
        var before = await SnapshotAsync();
        model.OfferShopping(f, "remove", "Compra", [new { name = "Leche" }]);

        Assert.Contains("Quitados de «Compra»:\n• «leche» · 2 litros", await Reply(h, "@fixture_bot quita la leche", 790));
        Assert.Equal(["pan", "turrón"], (await scenario.Items(list)).OrderBy(item => item.Order).Select(item => item.Name.Value));
        await f.Send(new AddItemToList.Command(list, "velas", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        Assert.Equal("Deshecho. Vuelven a estar en «Compra»:\n• «leche» · 2 litros", await ButtonReply(h, 791, Undo));

        Assert.Equal(before, (await SnapshotAsync()).Where(item => item.Name != "velas"));

        async Task<(Guid Id, string Name, string? Quantity, string? Note, bool Important, bool Checked, Guid? Creator)[]> SnapshotAsync() =>
            [.. (await scenario.Items(list)).OrderBy(item => item.Order).Select(item =>
                (item.Id.Value, item.Name.Value, item.Quantity, item.Note, item.Importance, item.Checked, item.CreatedByMemberId))];
    }

    [TelegramPostgreSqlFact]
    public async Task A_removed_product_is_not_put_back_twice_or_after_a_day()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        await RemoveAsync("leche", 800);
        await f.Send(new AddItemToList.Command(list, "Leche", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        Assert.Equal("No he deshecho nada: «leche» ya está otra vez en «Compra».", await ButtonReply(h, 801, Undo));
        await RemoveAsync("turrón", 802);
        await using (var db = f.Open())
        {
            await DomusMind.Infrastructure.BackgroundJobs.Telegram.TelegramExecutionRetention.PurgeAsync(db,
                f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>(), f.Clock.Now.UtcDateTime.AddHours(25), default);
            Assert.All(await db.Set<TelegramShoppingProposal>().AsNoTracking().ToListAsync(), change => Assert.Null(change.UndoRemoved));
        }

        Assert.Equal("No he deshecho nada: ha pasado demasiado tiempo.", await ButtonReply(h, 803, Undo));

        Assert.Equal(["pan", "Leche"], (await scenario.Items(list)).OrderBy(item => item.Order).Select(item => item.Name.Value));

        async Task RemoveAsync(string product, long update)
        {
            model.OfferShopping(f, "remove", "Compra", [new { name = product }]);
            Assert.Contains("Quitados de «Compra»", await Reply(h, "@fixture_bot Synthetic request", update));
        }
    }

    [TelegramPostgreSqlFact]
    public async Task Removing_asks_which_of_two_products_with_the_same_name()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        await f.Send(new AddItemToList.Command(list, "leche", null, "de avena", f.ManagerPersonId, f.ManagerId, f.FamilyId));
        model.OfferShopping(f, "remove", "Compra", [new { name = "leche" }]);

        Assert.Contains("¿Qué producto corresponde a «leche»?", await Reply(h, "@fixture_bot quita la leche", 810));
        Assert.Equal(4, (await scenario.Items(list)).Count);
        await ButtonReply(h, 811, f.Messages.Keyboards.Last().Buttons[1].Text);

        Assert.Equal("2 litros", Assert.Single(await scenario.Items(list), item => item.Name.Value == "leche").Quantity);
    }

    [TelegramPostgreSqlFact]
    public async Task A_product_marked_by_mistake_is_pending_again()
    {
        var model = new TelegramFixtureConversation();
        await using var scenario = await OpenAsync(model);
        var (h, f) = (scenario.Answers, scenario.Answers.Fixture);
        var list = await AddedAsync(scenario, model);
        var milk = (await scenario.Items(list)).Single(item => item.Name.Value == "leche").Id.Value;
        await f.Send(new ToggleListItem.Command(list, milk, f.MemberId, Checked: true));
        model.OfferShopping(f, "unmark", "Compra", [new { name = "leche" }]);

        Assert.Contains("Pendientes otra vez en «Compra»:\n• «leche»", await Reply(h, "@fixture_bot Synthetic request", 820));
        Assert.DoesNotContain(await scenario.Items(list), item => item.Checked);
        Assert.Contains("Vuelven a estar comprados en «Compra»", await ButtonReply(h, 821, Undo));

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
            Assert.Contains("He creado la lista de compra «Navidad».", await Reply(h, "@fixture_bot Synthetic request", update));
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
        Assert.Equal([Undo, "Abrir lista"], f.Messages.Keyboards.Last().Buttons.Select(button => button.Text));
        return list;
    }

    private static async Task RetireAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramKeyboardRetirement>().RetireOneAsync(default);
    }

    private static async Task<ShoppingScenario> OpenAsync(TelegramFixtureConversation model, LoseCommittedShoppingAcknowledgement? fault = null,
        Action<IServiceCollection>? configure = null)
    {
        var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            model.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
            configure?.Invoke(services);
        }, enableLegacyApproval: false, inference: true);
        await SetConsent(scenario.Answers.Fixture, true);
        return scenario;
    }
}
