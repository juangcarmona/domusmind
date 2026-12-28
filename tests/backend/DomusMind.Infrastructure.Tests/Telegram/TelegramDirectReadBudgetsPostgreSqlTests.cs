using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Domain.HouseholdAssets;
using DomusMind.Domain.Lists;
using DomusMind.Domain.Lists.ValueObjects;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramDirectReadBudgetsPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Catalog_and_property_questions_keep_their_own_authorized_scope()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var h = await TelegramAnswerHarness.CreateAsync(f, capabilities: ["Agenda"]);
        Assert.Contains("no está autorizada", await AskAsync(h, "@fixture_bot ¿Qué listas hay activas?", 110));
        await EnableHouseholdReadAsync(f);
        await using var db = f.Open();
        var seeded = await db.Lists.SingleAsync(item => item.Id == ListId.From(h.SharedListId));
        seeded.Archive(f.Clock.Now.UtcDateTime);
        await db.SaveListsAsync();
        Assert.Contains("No hay listas compartidas activas", await AskAsync(h, "@fixture_bot ¿Qué listas hay activas?", 111));

        await using var assetDb = f.OpenAssets();
        var family = FamilyId.From(f.FamilyId);
        assetDb.Set<Asset>().AddRange(
            Asset.Create(AssetId.New(), family, "Casa de prueba", "Property"),
            Asset.Create(AssetId.New(), family, "Coche de prueba", "Vehicle"));
        var archived = Asset.Create(AssetId.New(), family, "CASA ARCHIVADA", "Property");
        archived.Archive();
        assetDb.Set<Asset>().Add(archived);
        var foreign = await db.Families.SingleAsync(item => item.Id != family);
        assetDb.Set<Asset>().Add(Asset.Create(AssetId.New(), foreign.Id, "CASA AJENA", "Property"));
        await assetDb.SaveChangesAsync();

        var reply = await AskAsync(h, "@fixture_bot ¿Qué casas tenemos?", 112);
        Assert.Contains("Casa de prueba", reply);
        Assert.DoesNotContain("Coche de prueba", reply);
        Assert.DoesNotContain("CASA ARCHIVADA", reply);
        Assert.DoesNotContain("CASA AJENA", reply);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Household_shopping_shows_a_complete_weekly_list_and_its_own_link_when_partial()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await EnableHouseholdReadAsync(f);
        await using var db = f.Open();
        var weekly = ShoppingList(f, "Compra semanal");
        AddProducts(f, weekly, 1, 40);
        var checkedItem = weekly.AddItem(ListItemId.New(), ListItemName.Create("COMPRADO"), null, null, f.Clock.Now.UtcDateTime);
        weekly.ToggleItem(checkedItem.Id, null, f.Clock.Now.UtcDateTime);
        var hidden = ShoppingList(f, "COMPRA PRIVADA");
        hidden.AddItem(ListItemId.New(), ListItemName.Create("PRODUCTO PRIVADO"), null, null, f.Clock.Now.UtcDateTime);
        db.Lists.AddRange(weekly, hidden);
        db.ListsContext.Entry(hidden).Property(x => x.Visibility).CurrentValue = ListVisibility.Private;
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveListsAsync();

        var reply = await AskAsync(harness, "@fixture_bot ¿Qué falta por comprar?", 100);
        Assert.Contains("Compra semanal", reply);
        Assert.Equal(40, ProductLines(reply));
        Assert.Contains("Producto 040", reply);
        Assert.DoesNotContain("COMPRADO", reply);
        Assert.DoesNotContain("COMPRA PRIVADA", reply);
        Assert.DoesNotContain("PRODUCTO PRIVADO", reply);
        Assert.DoesNotContain("Vista parcial", reply);
        Assert.DoesNotContain("/lists", reply);

        AddProducts(f, weekly, 41, 70);
        await db.SaveListsAsync();
        var partial = await AskAsync(harness, "@fixture_bot ¿Qué falta por comprar?", 101);
        Assert.Equal(63, ProductLines(partial));
        Assert.Contains("Vista parcial", partial);
        Assert.Contains("Abrir Listas: http://node-home.fixture.invalid/lists", partial);
        Assert.DoesNotContain("Abrir Agenda", partial);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Household_inventory_has_bounded_rows_and_links_to_its_own_surface()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await EnableHouseholdReadAsync(f);
        await using var db = f.Open();
        await using var assetDb = f.OpenAssets();
        var assets = Enumerable.Range(1, 70).Select(number =>
            Asset.Create(AssetId.New(), FamilyId.From(f.FamilyId), $"Activo {number:D3}", "Property"));
        assetDb.Set<Asset>().AddRange(assets);
        await assetDb.SaveChangesAsync();

        var reply = await AskAsync(harness, "@fixture_bot ¿Qué tenemos en el inventario?", 100);
        Assert.Equal(64, reply.Split('\n').Count(line => line.StartsWith("• Activo ", StringComparison.Ordinal)));
        Assert.Contains("Vista parcial", reply);
        Assert.Contains("Abrir Mis cosas: http://node-home.fixture.invalid/assets", reply);
        Assert.DoesNotContain("Abrir Agenda", reply);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Temporary_direct_read_and_inference_keep_their_smaller_bound()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        var harness = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await using var db = f.Open();
        var weekly = ShoppingList(f, "Compra semanal");
        AddProducts(f, weekly, 1, 40);
        db.Lists.Add(weekly);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveListsAsync();

        var reply = await AskAsync(harness, "@fixture_bot ¿Qué falta por comprar?", 100);
        Assert.Equal(19, ProductLines(reply));
        Assert.Contains("Vista parcial", reply);
        Assert.Contains("Abrir Listas: http://node-home.fixture.invalid/lists", reply);
        Assert.Equal(0, f.Assistant.Calls);

        await EnableHouseholdReadAsync(f);
        await AskAsync(harness, "@fixture_bot compara las listas de la familia", 101);
        Assert.Equal(1, f.Assistant.Calls);
        using var context = JsonDocument.Parse(f.Assistant.Last!.AuthorizedContext);
        Assert.Equal(20, context.RootElement.GetProperty("Rows").GetArrayLength());
        Assert.True(context.RootElement.GetProperty("Truncated").GetBoolean());
    }

    [Fact]
    public void Transport_limit_keeps_the_correct_followup_link()
    {
        var parts = TelegramAnswerText.Parts("DomusMind", new string('x', 15_000),
            "http://node-home.fixture.invalid/lists", "Abrir Listas");

        var reply = Assert.Single(parts);
        Assert.Contains("demasiado extensa", reply);
        Assert.Contains("Abrir Listas: http://node-home.fixture.invalid/lists", reply);
        Assert.True(reply.Length <= 3500);
    }

    private static SharedList ShoppingList(TelegramDatabaseFixture f, string name) =>
        SharedList.Create(ListId.New(), FamilyId.From(f.FamilyId), ListName.Create(name), ListKind.Create("shopping"),
            null, null, null, f.Clock.Now.UtcDateTime);

    private static void AddProducts(TelegramDatabaseFixture f, SharedList list, int first, int last)
    {
        for (var number = first; number <= last; number++)
            list.AddItem(ListItemId.New(), ListItemName.Create($"Producto {number:D3}"), "1 unidad", null, f.Clock.Now.UtcDateTime);
    }

    private static int ProductLines(string reply) =>
        reply.Split('\n').Count(line => line.StartsWith("• Producto ", StringComparison.Ordinal));

    private static async Task<string> AskAsync(TelegramAnswerHarness harness, string question, long updateId)
    {
        var before = harness.Fixture.Messages.Sent.Count;
        var id = await harness.Mention(question, updateId);
        Assert.True(await harness.Produce(id));
        await harness.Deliver(id);
        var newMessages = harness.Fixture.Messages.Sent.Skip(before).ToArray();
        Assert.InRange(newMessages.Length, 1, 4);
        Assert.All(newMessages, message => Assert.True(message.Text.Length <= 3500));
        return string.Join("\n", newMessages.Select(message => message.Text));
    }

    private static async Task EnableHouseholdReadAsync(TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        var household = await db.Families.SingleAsync(x => x.Id == FamilyId.From(f.FamilyId));
        household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        var disclosure = (await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId))).Disclosures.Revision;
        await f.Send(new SaveTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId,
            new(pairing.Id, pairing.Generation, null, null, disclosure, true, false, "09:00")));
    }
}
