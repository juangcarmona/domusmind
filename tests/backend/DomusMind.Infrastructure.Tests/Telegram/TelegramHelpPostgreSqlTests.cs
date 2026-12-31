using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Ambiguous_pdf_captions_get_one_reply_and_no_file_access_until_an_explicit_caption()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        await harness.ReceiveAsync("@fixture_bot MENÚ-AMBIGUO-SINTÉTICO", 10);
        await harness.ReceiveAsync("@fixture_bot MENÚ-AMBIGUO-SINTÉTICO", 10);
        await harness.ReceiveAsync("@fixture_bot, guarda este menú", 11);
        await harness.ReceiveAsync("@fixture_bot /save_family", 12);
        await harness.ReceiveAsync("@fixture_bot", 13);
        await harness.ReceiveAsync(null, 14);
        await harness.ReceiveAsync("@fixture_bot Menú", 15, mention: false);
        await harness.ReceiveAsync("@fixture_bot Menú", 16, forwarded: true);
        await harness.ReceiveAsync("@fixture_bot Menú", 17, senderId: 11110);
        await harness.ReceiveAsync("@fixture_bot Menú", 18, mimeType: "image/png");
        await harness.ReceiveAsync("Menú enero @fixture_bot", 19);
        await harness.ReceiveAsync("@fixture_bot /save_family Menú" + new string(' ', 525), 20);

        await using var db = harness.Fixture.Open();
        var executions = await db.Set<TelegramExecutionRecord>().AsNoTracking().OrderBy(row => row.UpdateId).ToListAsync();
        Assert.Equal(new long[] { 10, 11, 12, 13, 19, 20 }, executions.Select(row => row.UpdateId));
        var bodies = harness.Fixture.Services.GetRequiredService<ITelegramTransientBodies>();
        foreach (var execution in executions)
        {
            Assert.True(TelegramHelp.IsExecution(execution));
            Assert.Equal(nameof(TelegramHelpTopic.PdfCaption),
                bodies.Read(execution.Id, "input", execution.InputCiphertext, execution.BodyExpiresAtUtc));
            Assert.True(await harness.Answers.Produce(execution.Id));
            await harness.Answers.Deliver(execution.Id);
            await harness.Answers.Deliver(execution.Id);
        }
        await harness.ProcessAsync();
        Assert.Empty(await db.Docs().Set<HouseholdDocument>().ToListAsync());
        Assert.Empty(await db.Set<TelegramDocumentImportRecord>().ToListAsync());
        Assert.Empty(Directory.GetFiles(harness.Root, "*", SearchOption.AllDirectories));
        Assert.Equal(0, harness.Files.Calls);
        Assert.Equal(6, harness.Fixture.Messages.Sent.Count);
        Assert.All(harness.Fixture.Messages.Sent, message =>
        {
            Assert.Equal(TelegramDatabaseFixture.ChatId, message.ChatId);
            Assert.Contains("\n@fixture_bot /save_family", message.Text);
            Assert.Contains("\n@fixture_bot /save_private", message.Text);
            Assert.Contains("\n@fixture_bot /save_search", message.Text);
            Assert.Contains("requiere habilitar la búsqueda", message.Text);
            Assert.DoesNotContain("MENÚ-AMBIGUO-SINTÉTICO", message.Text);
        });
        Assert.Equal(new long?[] { 10, 11, 12, 13, 19, 20 }, harness.Fixture.Messages.Sent.Select(message => message.Reply));

        await harness.ReceiveAsync("@fixture_bot /save_private Contrato sintético", 21);
        await harness.ProcessAsync();
        Assert.Equal(1, harness.Files.Calls);
        var document = await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync();
        Assert.Equal("Contrato sintético", document.Title);
        Assert.Empty(document.Grants);
        Assert.Equal(21, harness.Fixture.Messages.Sent[^1].Reply);
    }

    [TelegramPostgreSqlFact]
    public async Task Help_gives_examples_and_uses_no_model_and_no_household_information()
    {
        if (!OperatingSystem.IsLinux()) return;
        var model = new TelegramFixtureConversation();
        await using var harness = await ImportHarness.CreateAsync(configure: model.Register);
        harness.Files.ImportsEnabled = false;
        harness.Fixture.Sql.Readers.Clear();

        var help = await harness.Answers.Mention("@fixture_bot /help", 40);
        Assert.True(await harness.Answers.Produce(help));
        await harness.Answers.Deliver(help);

        var sent = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Equal((TelegramDatabaseFixture.ChatId, 20L), (sent.ChatId, sent.Reply));
        foreach (var example in new[] { "/today", "/tomorrow", "/lists", "¿Qué falta por comprar?", "¿Qué tenemos en el inventario?", "¿Qué dice el menú?" })
            Assert.Contains(example, sent.Text);
        Assert.Contains("requiere habilitar la búsqueda en el grupo", sent.Text);
        Assert.Contains("El guardado de PDF desde Telegram requiere activación", sent.Text);
        Assert.Equal(0, model.Calls);
        foreach (var table in new[] { "calendar_events", "shared_lists", "household_tasks", "household_assets", "household_documents" })
            Assert.DoesNotContain(harness.Fixture.Sql.Readers, query => query.Contains(table, StringComparison.OrdinalIgnoreCase));
    }

    [TelegramPostgreSqlFact]
    public async Task Help_has_no_read_grant_reports_disabled_flags_and_does_not_repeat_an_uncertain_reply()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        harness.Files.ImportsEnabled = false;
        var help = await harness.Answers.Mention("@fixture_bot /help", 20);
        Assert.True(await harness.Answers.Produce(help));
        harness.Fixture.Messages.Result = new("Uncertain", "synthetic_timeout");
        await harness.Answers.Deliver(help);
        await harness.Answers.Deliver(help);

        var sent = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Equal(20, sent.Reply);
        Assert.Contains("/today", sent.Text);
        Assert.Contains("@fixture_bot ¿Qué falta por comprar?", sent.Text);
        Assert.Contains("@fixture_bot ¿Qué tenemos en el inventario?", sent.Text);
        Assert.Contains("@fixture_bot ¿Qué dice el menú?", sent.Text);
        var lines = sent.Text.Split('\n');
        Assert.Contains("@fixture_bot /save_family Menú de ejemplo", lines);
        Assert.Contains("@fixture_bot /save_private Título de ejemplo", lines);
        Assert.Contains("@fixture_bot /save_search Menú de ejemplo", lines);
        Assert.InRange(sent.Text.Length, 1, 1000);
        Assert.Contains("requiere habilitar la búsqueda", sent.Text);
        Assert.Contains("requiere activación", sent.Text);

        await harness.ReceiveAsync("@fixture_bot guarda este menú", 21);
        await harness.ReceiveAsync("@fixture_bot /save_family Menú", 22);
        await using var db = harness.Fixture.Open();
        var row = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(execution => execution.UpdateId == 21);
        Assert.True(await harness.Answers.Produce(row.Id));
        await harness.Answers.Deliver(row.Id);
        Assert.Equal(2, harness.Fixture.Messages.Sent.Count);
        Assert.Contains("sube el PDF en Documentos de DomusMind", harness.Fixture.Messages.Sent[1].Text);
        Assert.Equal("Uncertain", (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(execution => execution.Id == help)).State);
        Assert.Empty(await db.Set<TelegramReadGrantRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramDocumentImportRecord>().ToListAsync());
        Assert.Equal(0, harness.Files.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Help_rechecks_complete_audience_and_a_revoked_sender_cannot_get_an_ambiguous_pdf_reply()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        await harness.ReceiveAsync("@fixture_bot guarda este menú", 30, senderId: TelegramDatabaseFixture.HumanId + 1);
        await using var db = harness.Fixture.Open();
        var aid = await db.Set<TelegramExecutionRecord>().AsNoTracking().Select(row => row.Id).SingleAsync();
        Assert.True(await harness.Answers.Produce(aid));
        harness.Fixture.Bot.Count = 4;
        await harness.Answers.Deliver(aid);
        Assert.Empty(harness.Fixture.Messages.Sent);
        Assert.Equal("Cancelled", (await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync()).State);

        harness.Fixture.Bot.Count = 3;
        await harness.ReceiveAsync("@fixture_bot guarda este menú", 31, senderId: TelegramDatabaseFixture.HumanId + 1);
        var revokedAid = await db.Set<TelegramExecutionRecord>().AsNoTracking().Where(row => row.UpdateId == 31)
            .Select(row => row.Id).SingleAsync();
        Assert.True(await harness.Answers.Produce(revokedAid));
        await harness.Fixture.Send(new RevokeTelegramIdentityCommand(harness.Fixture.FamilyId, harness.Fixture.MemberId));
        await harness.Answers.Deliver(revokedAid);
        await harness.ReceiveAsync("@fixture_bot guarda este menú", 32, senderId: TelegramDatabaseFixture.HumanId + 1);
        Assert.Empty(await db.Set<TelegramExecutionRecord>().Where(row => row.UpdateId == 32).ToListAsync());
        Assert.Empty(harness.Fixture.Messages.Sent);
        Assert.Equal(0, harness.Files.Calls);
    }
}
