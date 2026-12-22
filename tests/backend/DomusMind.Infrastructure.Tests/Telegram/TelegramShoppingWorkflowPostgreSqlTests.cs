using System.Text.Json.Nodes;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists.AddItemToList;
using DomusMind.Application.Features.Lists.ToggleListItem;
using DomusMind.Domain.Lists;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Tests.Integrations.Herd;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramShoppingWorkflowPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Disclosure_two_expands_on_first_product_batch_using_the_v02_wire()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartShoppingPlannerAsync(requests);
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            server.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false);
        await ApprovePreviousDisclosure(scenario.Answers.Fixture);
        await CreateAddPurchaseAndReadAsync(scenario);
        Assert.Equal(4, requests.Count);
        Assert.All(requests, r => Assert.Equal("herd-family-intent/0.2", r["protocol"]!.GetValue<string>()));
        Assert.False(requests[0]["hasCurrentShoppingList"]!.GetValue<bool>());
        Assert.All(requests.Skip(1), r => Assert.True(r["hasCurrentShoppingList"]!.GetValue<bool>()));
        Assert.Equal(4, requests[0]["allowedIntents"]!.AsArray().Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Fresh_approval_duplicate_choices_lost_commit_revocation_and_restart_are_fenced()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartShoppingPlannerAsync(requests);
        var fault = new LoseCommittedShoppingAcknowledgement();
        await using var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            server.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false);
        var h = scenario.Answers;
        var f = h.Fixture;
        await Reply(h, "@fixture_bot Crea una lista de la compra para Navidad", 320);
        Assert.Contains("marcarlos como comprados", f.Messages.Sent.Last().Text);
        await ButtonReply(h, 321, "Activar y crear");
        await using var db = f.Open();
        var originalList = (await db.Lists.AsNoTracking().SingleAsync()).Id.Value;
        var duplicateList = await scenario.AddList("Navidad", "shopping");

        // A second member has no current list. Identical list names require an explicit choice.
        var request = await Accept(h, scenario.Update("@fixture_bot Añade 2 litros de leche y turrón", 322,
            TelegramDatabaseFixture.HumanId + 1), 322);
        Assert.True(await h.Produce(request));
        await h.Deliver(request);
        Assert.Contains("¿En qué lista", f.Messages.Sent.Last().Text);
        Assert.False(requests.Last()["hasCurrentShoppingList"]!.GetValue<bool>());
        var choiceLabel = f.Messages.Keyboards.Last().Buttons[0].Text;
        var wrongChoice = Press(f, 323, choiceLabel);
        var pick = Press(f, 324, choiceLabel, sender: TelegramDatabaseFixture.HumanId + 1);
        await h.Process([wrongChoice]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 323));
        var selection = await Accept(h, pick, 324);
        Assert.True(await h.Produce(selection));
        await h.Deliver(selection);
        Assert.True(requests.Last()["hasCurrentShoppingList"]!.GetValue<bool>());

        var confirm = Press(f, 325, "Añadir productos", sender: TelegramDatabaseFixture.HumanId + 1);
        var secondTap = Press(f, 326, "Añadir productos", sender: TelegramDatabaseFixture.HumanId + 1);
        await h.Process([confirm, secondTap]);
        var admitted = await db.Set<TelegramExecutionRecord>().Where(row => row.UpdateId == 325 || row.UpdateId == 326)
            .OrderBy(row => row.UpdateId).Select(row => row.Id).ToArrayAsync();
        Assert.Equal(2, admitted.Length);
        fault.Arm();
        Assert.True(await h.Produce(admitted[0]));
        Assert.True(fault.FaultOccurred);
        Assert.False(await h.Produce(admitted[1]));
        f.Messages.Result = new("Uncertain", "transport_unknown");
        await h.Deliver(admitted[0]);
        Assert.Equal("Uncertain", await scenario.State(admitted[0]));
        await h.Deliver(admitted[0]);
        Assert.Equal(2, (await scenario.Items(originalList)).Count + (await scenario.Items(duplicateList)).Count);
        f.Messages.Result = new("Confirmed", "telegram_accepted", 7001);

        var text = "@fixture_bot Marca la leche como comprada";
        var memberRequest = await Accept(h, scenario.Update(text, 327, TelegramDatabaseFixture.HumanId + 1), 327);
        Assert.True(await h.Produce(memberRequest));
        await h.Deliver(memberRequest);
        var revoke = Press(f, 328, "Marcar comprados", sender: TelegramDatabaseFixture.HumanId + 1);
        var afterRestart = Press(f, 329, "Marcar comprados", sender: TelegramDatabaseFixture.HumanId + 1);
        var accepted = await Accept(h, revoke, 328);
        var settings = await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId));
        await f.Send(new SetTelegramShoppingConsentCommand(f.FamilyId, f.ManagerId,
            new(settings.Pairing!.Id, settings.Pairing.Generation, settings.FamilyActions!.Revision, false, FamilyActions: true)));
        Assert.False(await h.Produce(accepted));
        Assert.DoesNotContain(await scenario.Items(originalList), item => item.Checked);
        Assert.DoesNotContain(await scenario.Items(duplicateList), item => item.Checked);

        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        await using var recovery = f.Services.CreateAsyncScope();
        var store = recovery.ServiceProvider.GetRequiredService<TelegramStreamStore>();
        var next = (await store.AcquireAsync(TelegramDatabaseFixture.BotId, Guid.NewGuid(), default))!;
        f.Stream.Snapshot = new(true, next.Epoch);
        var successor = new TelegramAnswerHarness(f, next);
        await successor.Process([]);
        await recovery.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
            .RevalidateAsync(TelegramDatabaseFixture.BotId, next.OwnerId, next.Epoch, default);
        await successor.Process([afterRestart]);
        Assert.Equal(h.Lease.Epoch + 1, next.Epoch);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 329));
    }

    [TelegramPostgreSqlFact]
    public async Task Named_list_batch_rolls_back_policy_on_later_item_failure_and_sets_mixed_purchases()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartShoppingPlannerAsync(requests);
        var fault = new RejectLaterProduct();
        await using var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            server.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false);
        var h = scenario.Answers;
        var f = h.Fixture;
        await ApprovePreviousDisclosure(f);
        var list = await scenario.AddList("Navidad", "shopping");
        await Reply(h, "@fixture_bot Añade 2 litros de leche y turrón a la lista Navidad", 340);
        var confirmation = await Accept(h, Press(f, 341, "Activar y añadir"), 341);
        fault.Armed = true;
        Assert.False(await h.Produce(confirmation));
        Assert.True(fault.Fired);
        Assert.Empty(await scenario.Items(list));
        await using var db = f.Open();
        Assert.Equal(2, (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision);
        Assert.False(await db.Set<TelegramShoppingProposal>().AnyAsync(p => p.DecisionExecutionId == confirmation));

        var explicitPreview = await Reply(h, "@fixture_bot añade leche a \"navidad\"", 342);
        Assert.Contains("leche", explicitPreview);
        Assert.DoesNotContain("turrón", explicitPreview);
        Assert.Contains("La autorización del grupo", explicitPreview);
        await ButtonReply(h, 343, "Activar y añadir");
        var milk = Assert.Single(await scenario.Items(list));
        Assert.Equal("leche", milk.Name.Value);
        Assert.Null(milk.Note);
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal(3, pairing.FamilyActionDisclosureRevision);
        Assert.Null(pairing.ShoppingAuthorizerUserId);

        await f.Send(new AddItemToListCommand(list, "turrón", null, null, f.ManagerPersonId, f.ManagerId, f.FamilyId));
        await Reply(h, "@fixture_bot Marca la leche y el turrón como comprados en la lista navidad", 344);
        var pending = await Accept(h, Press(f, 345, "Marcar comprados"), 345);
        // The ordinary web command wins the race to mark milk before Telegram commits its mixed batch.
        await f.Send(new ToggleListItemCommand(list, milk.Id.Value, f.ManagerId, Checked: true));
        Assert.True(await h.Produce(pending));
        await h.Deliver(pending);
        Assert.Equal(2, (await scenario.Items(list)).Count);
        Assert.All(await scenario.Items(list), item => Assert.True(item.Checked));
        Assert.Contains("Comprados", f.Messages.Sent.Last().Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Case_insensitive_named_list_collision_requires_a_choice()
    {
        var requests = new List<JsonNode>();
        await using var server = await StartShoppingPlannerAsync(requests);
        await using var scenario = await ShoppingScenario.CreateAsync(configure: services =>
        {
            server.Register(services);
            services.AddScoped<TelegramFamilyActionPlanning>();
        }, enableLegacyApproval: false);
        var h = scenario.Answers;
        var f = h.Fixture;
        await ApprovePreviousDisclosure(f);
        var upper = await scenario.AddList("NAVIDAD", "shopping");
        var title = await scenario.AddList("Navidad", "shopping");

        Assert.Contains("¿En qué lista", await Reply(h, "@fixture_bot añade leche a \"navidad\"", 350));
        var buttons = f.Messages.Keyboards.Last().Buttons;
        Assert.Equal(3, buttons.Count);
        var choice = Assert.Single(buttons, b => b.Text.EndsWith(". Navidad", StringComparison.Ordinal));
        var preview = await ButtonReply(h, 351, choice.Text);
        Assert.Contains("¿Añado a «Navidad»?", preview);
        Assert.Empty(await scenario.Items(upper));
        Assert.Empty(await scenario.Items(title));
        await ButtonReply(h, 352, "Activar y añadir");
        Assert.Empty(await scenario.Items(upper));
        Assert.Equal("leche", Assert.Single(await scenario.Items(title)).Name.Value);
    }

    private sealed class RejectLaterProduct : SaveChangesInterceptor
    {
        public bool Armed { get; set; }
        public bool Fired { get; private set; }

        public override ValueTask<InterceptionResult<int>> SavingChangesAsync(DbContextEventData eventData,
            InterceptionResult<int> result, CancellationToken cancellationToken = default)
        {
            if (Armed && eventData.Context!.ChangeTracker.Entries<ListItem>()
                .Any(item => item.State == EntityState.Added && item.Entity.Name.Value == "turrón"))
            {
                Armed = false;
                Fired = true;
                throw new DbUpdateException("Synthetic failure in the later product.");
            }
            return base.SavingChangesAsync(eventData, result, cancellationToken);
        }
    }

    internal static async Task ApprovePreviousDisclosure(TelegramDatabaseFixture f)
    {
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        await f.Send(new SetTelegramShoppingConsentCommand(f.FamilyId, f.ManagerId,
            new(pairing.Id, pairing.Generation, 0, true, FamilyActions: true, DisclosureRevision: 2), HonorLegacyOffer: true));
    }

    internal static async Task CreateAddPurchaseAndReadAsync(ShoppingScenario scenario)
    {
        var h = scenario.Answers;
        var f = h.Fixture;
        await using var db = f.Open();

        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Crea una lista de la compra para Navidad", 300), StringComparison.OrdinalIgnoreCase);
        await ButtonReply(h, 301, "Crear lista");
        var list = Assert.Single(await db.Lists.AsNoTracking().ToListAsync());
        var link = Assert.Single(f.Messages.Keyboards.Last().Buttons);
        Assert.EndsWith($"/lists/{list.Id.Value:D}", link.Url);
        Assert.Equal(2, (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision);
        var add = ClockReply(f, 302, f.Messages.Keyboards.Last().MessageId, text: "Añade 2 litros de leche y turrón");
        var proposed = await Accept(h, add, 302);
        Assert.True(await h.Produce(proposed));
        await h.Deliver(proposed);
        var preview = f.Messages.Sent.Last().Text;
        Assert.Contains("2 litros", preview);
        Assert.Contains("turrón", preview, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("marcarlos como comprados", preview);
        Assert.Empty(await scenario.Items(list.Id.Value));

        var other = Press(f, 303, "Activar y añadir", sender: TelegramDatabaseFixture.HumanId + 1);
        await h.Process([other]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 303));
        var repeat = Press(f, 305, "Activar y añadir");
        await ButtonReply(h, 304, "Activar y añadir");
        await h.Process([repeat]);
        var receipt = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal(3, receipt.FamilyActionDisclosureRevision);
        Assert.Null(receipt.ShoppingAuthorizerUserId);
        Assert.Null(receipt.ShoppingConsentGeneration);
        Assert.Equal(0, receipt.ShoppingConsentRevision);
        var items = (await scenario.Items(list.Id.Value)).ToArray();
        Assert.Equal(2, items.Length);
        Assert.Equal("2 litros", Assert.Single(items, item => item.Name.Value.Equals("leche", StringComparison.OrdinalIgnoreCase)).Quantity);

        await Reply(h, "@fixture_bot Marca la leche como comprada", 306);
        Assert.All(await scenario.Items(list.Id.Value), item => Assert.False(item.Checked));
        await ButtonReply(h, 307, "Marcar comprados");
        Assert.EndsWith($"/lists/{list.Id.Value:D}", Assert.Single(f.Messages.Keyboards.Last().Buttons).Url);
        await Reply(h, "@fixture_bot Marca la leche como comprada en la lista navidad", 308);
        await ButtonReply(h, 309, "Marcar comprados");
        items = (await scenario.Items(list.Id.Value)).ToArray();
        Assert.Equal("leche", Assert.Single(items, i => i.Checked).Name.Value, ignoreCase: true);
        Assert.Equal("turrón", Assert.Single(items, i => !i.Checked).Name.Value, ignoreCase: true);

        var outstanding = await Reply(h, "@fixture_bot ¿Qué falta por comprar?", 310);
        Assert.Contains("turrón", outstanding, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("leche", outstanding, StringComparison.OrdinalIgnoreCase);
    }

    private static Task<HerdFamilyIntentLoopback> StartShoppingPlannerAsync(List<JsonNode> requests) =>
        HerdFamilyIntentLoopback.StartAsync(request =>
        {
            requests.Add(request);
            var text = request["text"]!.GetValue<string>();
            if (text.StartsWith("Añade", StringComparison.OrdinalIgnoreCase)
                && !request["hasCurrentShoppingList"]!.GetValue<bool>()
                && !text.Contains("Navidad", StringComparison.OrdinalIgnoreCase))
                return Task.FromResult<JsonNode>(new JsonObject
                {
                    ["protocol"] = "herd-family-intent/0.2", ["turnId"] = request["turnId"]!.DeepClone(), ["status"] = "clarify",
                    ["proposal"] = null, ["clarification"] = new JsonObject { ["reason"] = "missing_list", ["choices"] = null },
                    ["code"] = null,
                });
            var (kind, args) = text.ToLowerInvariant() switch
            {
                var value when value.StartsWith("crea") => ("shopping.create", """{"name":"Navidad"}"""),
                var value when value.Contains("leche a ") => ("shopping.add",
                    """{"listName":"navidad","items":[{"name":"leche","quantity":null,"note":null}]}"""),
                var value when value.StartsWith("añade") => ("shopping.add",
                    """{"listName":null,"items":[{"name":"leche","quantity":"2 litros","note":null},{"name":"turrón","quantity":null,"note":null}]}"""),
                var value when value.Contains("turrón") => ("shopping.purchase",
                    """{"listName":"navidad","items":[{"name":"leche"},{"name":"turrón"}],"purchased":true}"""),
                _ => ("shopping.purchase", """{"listName":null,"items":[{"name":"leche"}],"purchased":true}"""),
            };
            var arguments = JsonNode.Parse(args)!;
            if (text.Contains("la lista navidad", StringComparison.OrdinalIgnoreCase))
                arguments["listName"] = "navidad";
            return Task.FromResult<JsonNode>(new JsonObject
            {
                ["protocol"] = "herd-family-intent/0.2", ["turnId"] = request["turnId"]!.DeepClone(), ["status"] = "proposed",
                ["proposal"] = new JsonObject { ["kind"] = kind, ["arguments"] = arguments },
                ["clarification"] = null, ["code"] = null,
            });
        });
}
