using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Lists;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Modules.Platform.Contracts;
using Microsoft.EntityFrameworkCore;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Household_agenda_reads_the_exact_tool_date_and_does_not_create_proposals()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        model.UseTool(f, ToolNames.ReadAgenda, new { from = h.Day.AddDays(1), to = h.Day.AddDays(1) });
        Assert.DoesNotContain("Cita compartida", await Reply(h, "@fixture_bot Synthetic request", 410));
        model.UseTool(f, ToolNames.ReadAgenda, new { from = h.Day, to = h.Day });
        var reply = await Reply(h, "@fixture_bot Synthetic request", 411);
        Assert.Contains("Cita compartida", reply);
        Assert.DoesNotContain("OWNER-ONLY-EXTERNAL-SENTINEL", reply);
        Assert.DoesNotContain("CROSS-HOUSEHOLD-SENTINEL", reply);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramOwlReceipt>().ToListAsync());
        Assert.Empty(await db.EventLog.ToListAsync());
        Assert.Equal(2, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Model_outage_keeps_direct_agenda_and_reports_an_unavailable_source()
    {
        var down = new TelegramFixtureConversation { Script = (_, _) => Task.FromResult<TelegramPlanningReply?>(null) };
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: down.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        Assert.Contains("no puedo interpretar", await Reply(h, "@fixture_bot Synthetic request", 409));
        Assert.Contains("Cita compartida", await Reply(h, "/today@fixture_bot", 410));

        f.Sql.BeforeRead = sql =>
        {
            if (sql.Contains("calendar_events", StringComparison.OrdinalIgnoreCase))
                throw new TimeoutException("SYNTHETIC_PROJECTION_FAILURE");
        };
        var unavailable = await Reply(h, "/today@fixture_bot", 411);
        Assert.Contains("La Agenda no está disponible en este momento.", unavailable);
        Assert.DoesNotContain("No hay entradas compartidas", unavailable);
        Assert.DoesNotContain("SYNTHETIC_PROJECTION_FAILURE", unavailable);
        Assert.Equal(1, down.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Direct_commands_bypass_the_model_and_revocation_during_an_unavailable_turn_blocks_delivery()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true);
        Assert.Contains("Cita compartida", await Reply(h, "/today@fixture_bot", 410));
        Assert.Equal(0, model.Calls);

        model.Script = async (_, _) =>
        {
            await f.WithdrawReadingAsync();
            return null;
        };
        var accepted = await h.Mention("@fixture_bot Synthetic request", 411);
        Assert.False(await h.Produce(accepted));
        await h.Deliver(accepted);
        Assert.Equal(1, model.Calls);
        Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Archived_target_creates_no_offer_and_does_not_block_a_fresh_list()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var archived = await scenario.AddList("Navidad", "shopping");
        await f.Send(new ArchiveList.Command(archived, f.ManagerId));
        model.OfferShopping(f, "add", "Navidad", [new { name = "Pan" }]);
        var keyboards = f.Messages.Keyboards.Count;
        Assert.Contains("No encuentro esa lista", await Reply(h, "@fixture_bot Synthetic request", 562));
        Assert.Equal(keyboards, f.Messages.Keyboards.Count);
        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramShoppingProposal>().ToListAsync());

        var fresh = await f.Send(new CreateList.Command(f.FamilyId, "Compra semanal", "shopping", null, null, f.ManagerId));
        model.OfferShopping(f, "add", "Compra semanal", [new { name = "Pan" }]);
        Assert.Contains("Compra semanal", await Reply(h, "@fixture_bot Synthetic request", 563));
        await ButtonReply(h, 564, "Añadir productos");
        Assert.Empty(await scenario.Items(archived));
        Assert.Equal("Pan", Assert.Single(await scenario.Items(fresh.ListId)).Name.Value);
    }

    [TelegramPostgreSqlFact]
    public async Task Explicit_name_resolves_to_the_live_replacement_after_the_old_list_is_renamed()
    {
        var model = new TelegramFixtureConversation { FromGroupMessages = true };
        await using var scenario = await OpenConversationAsync(model);
        var h = scenario.Answers;
        var f = h.Fixture;
        var original = await scenario.AddList("Navidad", "shopping");
        await f.Send(new RenameList.Command(original, "Fiesta anterior", f.ManagerId));
        var replacement = await f.Send(new CreateList.Command(f.FamilyId, "Navidad", "shopping", null, null, f.ManagerId));

        model.OfferShopping(f, "add", "Navidad", [new { name = "Pan" }]);
        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Synthetic request", 572));
        await ButtonReply(h, 573, "Añadir productos");
        Assert.Empty(await scenario.Items(original));
        Assert.Equal("Pan", Assert.Single(await scenario.Items(replacement.ListId)).Name.Value);
    }
}
