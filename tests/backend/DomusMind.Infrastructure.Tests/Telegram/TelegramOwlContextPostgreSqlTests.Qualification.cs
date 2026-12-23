using System.Text.Json.Nodes;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Lists.ArchiveList;
using DomusMind.Application.Features.Lists.CreateList;
using DomusMind.Application.Features.Lists.RenameList;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Tests.Integrations.Herd;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramOwlContextPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Household_agenda_requires_a_valid_Rooster_proposal_for_the_admitted_day()
    {
        var golden = JsonNode.Parse(File.ReadAllText(Path.Combine(AppContext.BaseDirectory, "Integrations", "Herd",
            "Fixtures", "herd-owl-context-v1.json")))!["examples"]!["shortSharedAgenda"]!["response"]!;
        var scope = "self";
        var proposedDate = "2026-12-14";
        var turnCount = 0;
        await using var server = await HerdFamilyIntentLoopback.StartAsync(_ => throw new InvalidOperationException(),
            (operation, request) =>
            {
                Assert.Equal("turn", operation);
                Assert.Equal("¿Qué toca hoy?", request["text"]!.GetValue<string>());
                Assert.Equal("2026-12-14", request["householdDate"]!.GetValue<string>());
                Assert.Equal("agenda.read", Assert.Single(request["allowedIntents"]!.AsArray())!.GetValue<string>());
                turnCount++;
                var reply = golden.DeepClone();
                reply["turnId"] = request["requestId"]!.DeepClone();
                reply["proposal"]!["arguments"]!["date"] = proposedDate;
                reply["proposal"]!["arguments"]!["scope"] = scope;
                return Task.FromResult(reply);
            });
        var services = new ServiceCollection();
        server.Register(services, enableOwl: true);
        await using var provider = services.BuildServiceProvider();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(provider.GetRequiredService<ITelegramOwlCoordinator>());
        var h = scenario.Answers;
        await using var db = h.Fixture.Open();

        Assert.Contains("No he podido consultar la Agenda", await Reply(h, "@fixture_bot ¿Qué toca hoy?", 410));
        Assert.Empty(await db.Set<TelegramOwlReceipt>().ToListAsync());
        scope = "household";
        proposedDate = "2026-12-22";
        Assert.Contains("No he podido consultar la Agenda", await Reply(h, "@fixture_bot ¿Qué toca hoy?", 411));
        Assert.Empty(await db.Set<TelegramOwlReceipt>().ToListAsync());

        proposedDate = "2026-12-14";
        Assert.Contains("Cena familiar", await Reply(h, "@fixture_bot ¿Qué toca hoy?", 412));
        var receipt = await db.Set<TelegramOwlReceipt>().SingleAsync();
        var execution = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.UpdateId == 412);
        Assert.Equal(execution.Id, receipt.ExecutionId);
        Assert.Equal(execution.Id, receipt.TurnId);
        Assert.Equal("read", receipt.Outcome);
        Assert.Equal(3, turnCount);
    }

    [TelegramPostgreSqlFact]
    public async Task Filtered_choice_creates_no_acknowledgement_and_does_not_block_an_explicit_action()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        await Reply(h, "@fixture_bot Crea una lista para Navidad", 560);
        await ButtonReply(h, 561, "Crear lista");
        await using var receipts = f.Services.CreateAsyncScope();
        Assert.True(await receipts.ServiceProvider.GetRequiredService<TelegramOwlReceipts>().ReconcileAsync(null, default));
        await using var db = f.Open();
        var list = await db.Lists.SingleAsync();
        await f.Send(new ArchiveListCommand(list.Id.Value, f.ManagerId));
        owl.Choices = [new(Guid.NewGuid(), list.Id.Value, "Navidad")];
        var keyboards = f.Messages.Keyboards.Count;
        Assert.Contains("Indica el nombre de la lista", await Reply(h, "@fixture_bot Añade pan", 562));
        Assert.Equal(keyboards, f.Messages.Keyboards.Count);
        var choice = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.UpdateId == 562);
        Assert.False(await db.Set<TelegramOwlReceipt>().AnyAsync(r => r.ExecutionId == choice.Id));

        var fresh = await f.Send(new CreateListCommand(f.FamilyId, "Compra semanal", "shopping", null, null, f.ManagerId));
        Assert.Contains("Compra semanal", await Reply(h, "@fixture_bot Añade pan a Compra semanal", 563));
        await ButtonReply(h, 564, "Activar y añadir");
        Assert.Empty(await scenario.Items(list.Id.Value));
        Assert.Equal("pan", Assert.Single(await scenario.Items(fresh.ListId)).Name.Value);
    }

    [TelegramPostgreSqlFact]
    public async Task Explicit_name_acknowledges_the_live_replacement_after_the_remembered_list_is_renamed()
    {
        var owl = new RecordedOwl();
        await using var scenario = await TelegramOwlTranscript.OpenAsync(owl);
        var h = scenario.Answers;
        var f = h.Fixture;
        await Reply(h, "@fixture_bot Crea una lista para Navidad", 570);
        await ButtonReply(h, 571, "Crear lista");
        await using var receipts = f.Services.CreateAsyncScope();
        Assert.True(await receipts.ServiceProvider.GetRequiredService<TelegramOwlReceipts>().ReconcileAsync(null, default));
        await using var db = f.Open();
        var original = await db.Lists.SingleAsync();
        await f.Send(new RenameListCommand(original.Id.Value, "Fiesta anterior", f.ManagerId));
        var replacement = await f.Send(new CreateListCommand(f.FamilyId, "Navidad", "shopping", null, null, f.ManagerId));

        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Añade pan a Navidad", 572));
        Assert.True(await db.Set<TelegramOwlReceipt>().AnyAsync(r => r.ResourceId == original.Id.Value
            && r.AcknowledgedAtUtc != null));
        await ButtonReply(h, 573, "Activar y añadir");
        await using var scope = f.Services.CreateAsyncScope();
        Assert.True(await scope.ServiceProvider.GetRequiredService<TelegramOwlReceipts>().ReconcileAsync(null, default));
        Assert.Empty(await scenario.Items(original.Id.Value));
        Assert.Equal("pan", Assert.Single(await scenario.Items(replacement.ListId)).Name.Value);
        Assert.True(await db.Set<TelegramOwlReceipt>().AnyAsync(r => r.ResourceId == replacement.ListId
            && r.AcknowledgedAtUtc != null && r.Outcome == "applied"));
    }
}
