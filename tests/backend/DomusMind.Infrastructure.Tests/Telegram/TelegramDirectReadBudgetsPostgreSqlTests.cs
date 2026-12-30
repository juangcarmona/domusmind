using DomusMind.Agents.Contracts;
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
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true, capabilities: ["Agenda"]);
        Assert.Contains("no está autorizada", await AskAsync(h, "/lists@fixture_bot", 110));
        await EnableHouseholdReadAsync(f);
        await using var db = f.Open();
        var seeded = await db.Lists.SingleAsync(item => item.Id == ListId.From(h.SharedListId));
        seeded.Archive(f.Clock.Now.UtcDateTime);
        await db.SaveListsAsync();
        Assert.Contains("No hay resultados en el alcance autorizado", await AskAsync(h, "/lists@fixture_bot", 111));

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

        model.UseTool(f, TelegramToolNames.ReadAssets, new { });
        var reply = await AskAsync(h, "@fixture_bot Synthetic inventory request", 112);
        Assert.Contains("Casa de prueba", reply);
        Assert.Contains("Coche de prueba", reply);
        Assert.DoesNotContain("CASA ARCHIVADA", reply);
        Assert.DoesNotContain("CASA AJENA", reply);
        Assert.Equal(1, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Direct_lists_show_shared_products_and_link_to_lists_when_partial()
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

        var reply = await AskAsync(harness, "/lists@fixture_bot", 100);
        Assert.Contains("Compra semanal", reply);
        Assert.Equal(40, ProductLines(reply));
        Assert.Contains("Producto 040", reply);
        Assert.Contains("COMPRADO", reply);
        Assert.DoesNotContain("COMPRA PRIVADA", reply);
        Assert.DoesNotContain("PRODUCTO PRIVADO", reply);
        Assert.DoesNotContain("Vista parcial", reply);
        Assert.DoesNotContain("/lists", reply);

        AddProducts(f, weekly, 41, 70);
        await db.SaveListsAsync();
        var partial = await AskAsync(harness, "/lists@fixture_bot", 101);
        Assert.InRange(ProductLines(partial), 59, 63);
        Assert.Contains("Vista parcial", partial);
        Assert.Contains("Abrir Listas: http://node-home.fixture.invalid/lists", partial);
        Assert.DoesNotContain("Abrir Agenda", partial);
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Inventory_tool_bounds_the_projection_before_reaching_the_model()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var harness = await TelegramAnswerHarness.CreateAsync(f, inference: true, capabilities: ["Agenda"]);
        await EnableHouseholdReadAsync(f);
        await using var assetDb = f.OpenAssets();
        var assets = Enumerable.Range(1, 70).Select(number =>
            Asset.Create(AssetId.New(), FamilyId.From(f.FamilyId), $"Activo {number:D3}", "Property"));
        assetDb.Set<Asset>().AddRange(assets);
        await assetDb.SaveChangesAsync();

        model.UseTool(f, TelegramToolNames.ReadAssets, new { }, "Synthetic inventory summary", ObserveBoundedProjection);
        Assert.Contains("Synthetic inventory summary", await AskAsync(harness, "@fixture_bot Synthetic inventory request", 100));
        Assert.Equal(1, model.Calls);

        var queued = await harness.Mention("@fixture_bot Synthetic followup", 101);
        Assert.True(await harness.Produce(queued));
        await using var core = f.Open();
        Assert.Equal(1, await core.Set<TelegramReadGrantRecord>().Where(grant => grant.ExpiresAtUtc == null)
            .ExecuteUpdateAsync(setters => setters.SetProperty(grant => grant.RevokedAtUtc, f.Clock.Now.UtcDateTime)));
        await harness.Deliver(queued);
        Assert.Single(f.Messages.Sent);
        Assert.Equal("Cancelled", (await core.Set<TelegramExecutionRecord>().AsNoTracking()
            .SingleAsync(row => row.Id == queued)).State);
    }

    [TelegramPostgreSqlFact]
    public async Task Temporary_direct_read_and_inference_keep_their_smaller_bound()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var harness = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        await using var db = f.Open();
        var weekly = ShoppingList(f, "Compra semanal");
        AddProducts(f, weekly, 1, 40);
        db.Lists.Add(weekly);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        await db.SaveListsAsync();

        var reply = await AskAsync(harness, "/lists@fixture_bot", 100);
        Assert.InRange(ProductLines(reply), 16, 20);
        Assert.Contains("Vista parcial", reply);
        Assert.Contains("Abrir Listas: http://node-home.fixture.invalid/lists", reply);
        Assert.Equal(0, f.Assistant.Calls);

        model.UseTool(f, ToolNames.ReadShopping, new { }, "Synthetic shopping summary", ObserveBoundedProjection);
        Assert.Contains("Synthetic shopping summary", await AskAsync(harness, "@fixture_bot Synthetic shopping request", 101));
        Assert.Equal(1, model.Calls);
    }

    private static void ObserveBoundedProjection(DomusMind.Modules.Platform.Contracts.TelegramToolResult result)
    {
        using var context = JsonDocument.Parse(result.Output);
        Assert.Equal(20, context.RootElement.GetProperty("rows").GetArrayLength());
        Assert.True(context.RootElement.GetProperty("truncated").GetBoolean());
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
        reply.Split('\n').Count(line => line.StartsWith("• Elemento:", StringComparison.Ordinal) && line.Contains("Producto ", StringComparison.Ordinal));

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
