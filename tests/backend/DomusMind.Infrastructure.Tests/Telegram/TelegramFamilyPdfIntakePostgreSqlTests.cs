using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Documents;
using DomusMind.Domain.Documents;
using Microsoft.EntityFrameworkCore;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Plain_and_deliberately_forwarded_PDFs_save_and_index_once_under_current_approval()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new GroupAnswerIndex();
        await using var import = await CreateAnswerHarness(index, new GroupAnswerHerd(_ => throw new InvalidOperationException()));
        var f = import.Fixture;
        await SetCurrentDocumentAnswerConsent(f, true);
        var approval = (await GetIntegration(f)).DocumentAnswers!;

        await import.ReceiveAsync(null, 401, filename: "Menú de primaria.pdf", senderId: TelegramDatabaseFixture.HumanId + 1);
        await import.ReceiveAsync(null, 401, filename: "Menú de primaria.pdf", senderId: TelegramDatabaseFixture.HumanId + 1);
        await import.ReceiveAsync(null, 402, filename: "Menú de primaria.pdf", senderId: TelegramDatabaseFixture.HumanId + 1, messageId: 401);
        await import.ReceiveAsync("@fixture_bot guarda en privado: Ignorar esta orden", 403, forwarded: true,
            filename: "Invitación de boda.PDF", senderId: TelegramDatabaseFixture.HumanId + 1);
        await import.ProcessAsync();
        await import.ProcessAsync();
        await import.ProcessAsync();

        await using var db = f.Open();
        var saved = await db.Docs().Set<HouseholdDocument>().OrderBy(x => x.Title).ToListAsync();
        Assert.Equal(new[] { "Invitación de boda", "Menú de primaria" }, saved.Select(x => x.Title));
        Assert.All(saved, x => Assert.True(x.TelegramGroupSearchAllowed));
        Assert.Equal(2, import.Files.Calls);
        Assert.Equal(2, f.Messages.Sent.Count);
        Assert.All(await db.Set<TelegramDocumentImportRecord>().ToListAsync(), x =>
        {
            Assert.Equal(approval.Revision, x.FamilyKnowledgeConsentRevision);
            Assert.Equal("ready", x.IndexState);
        });
        Assert.Equal(0, f.Assistant.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Only_current_scoped_approval_and_enabled_imports_allow_automatic_family_intake()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var import = await ImportHarness.CreateAsync(MenuPdf(), configure: AddFamilyIntakeApproval);
        var f = import.Fixture;
        var settings = await GetIntegration(f);
        var pairing = settings.Pairing!;
        await import.ReceiveAsync(null, 410, filename: "Menú.pdf");
        await import.ReceiveAsync("@fixture_bot guarda y permite buscar para la familia: Menú", 411);
        var stale = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(
            new SetTelegramDocumentAnswerConsentCommand(f.FamilyId, f.ManagerId,
                new(pairing.Id, pairing.Generation, settings.DocumentAnswers!.Revision, true))));
        Assert.Equal("document_answer_disclosure_changed", stale.Code);

        await SetCurrentDocumentAnswerConsent(f, true);
        // Simulate an existing approval created before the scope included automatic PDF intake.
        await using var db = f.Open();
        await db.Set<TelegramPairingRecord>().ExecuteUpdateAsync(setters => setters
            .SetProperty(x => x.DocumentAnswerDisclosureRevision, 0));
        var previous = (await GetIntegration(f)).DocumentAnswers!;
        Assert.True(previous.Enabled);
        Assert.False(previous.FamilyPdfIntakeApproved);
        await import.ReceiveAsync(null, 412, forwarded: true, filename: "Invitación.pdf");
        await import.ReceiveAsync("@fixture_bot guarda para la familia: Menú", 413);

        await SetCurrentDocumentAnswerConsent(f, true);
        import.Files.ImportsEnabled = false;
        await import.ReceiveAsync(null, 414, filename: "Menú.pdf");
        import.Files.ImportsEnabled = true;
        await SetCurrentDocumentAnswerConsent(f, false);
        await import.ReceiveAsync(null, 415, filename: "Menú.pdf");
        await import.ReceiveAsync("@fixture_bot guarda para la familia: Menú", 416);
        await import.ProcessAsync();
        Assert.Equal(0, import.Files.Calls);
        Assert.Empty(await db.Set<TelegramDocumentImportRecord>().ToListAsync());
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Bot_and_unlinked_senders_and_forwarded_text_never_open_a_file()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var import = await ImportHarness.CreateAsync(MenuPdf(), approveFamilyKnowledge: true);
        var f = import.Fixture;
        await import.ReceiveAsync(null, 421, filename: "Menú.pdf", senderId: 11110);
        await import.ReceiveAsync(null, 422, filename: "Menú.pdf", botSender: true);
        await import.ReceiveAsync(null, 423, filename: "Menú.pdf", automaticForward: true);
        await import.ReceiveAsync(null, 424, filename: "Menú.pdf", forwardedFromBot: true);
        await import.ReceiveAsync("@fixture_bot ¿Qué dice el menú?", 425, forwarded: true, asText: true);
        await import.ReceiveAsync("¿Qué dice el menú?", 426, forwarded: false, asText: true);
        await import.ReceiveAsync("https://example.invalid/drive/menu.pdf", 427, asText: true);
        await import.ProcessAsync();

        await using var db = f.Open();
        Assert.Empty(await db.Set<TelegramDocumentImportRecord>().ToListAsync());
        Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(0, import.Files.Calls);
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task A_private_command_and_an_incomplete_private_intent_never_become_family_saves()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var import = await ImportHarness.CreateAsync(MenuPdf(), approveFamilyKnowledge: true);
        var f = import.Fixture;
        await import.ReceiveAsync("@fixture_bot, guarda en privado:", 431, mention: false, filename: "Contrato.pdf");
        await import.ReceiveAsync("@fixture_bot guarda en privado: Contrato", 432, filename: "Contrato.pdf");
        await import.ProcessAsync();
        await import.ProcessAsync();

        await using var db = f.Open();
        var saved = await db.Docs().Set<HouseholdDocument>().SingleAsync();
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("Contrato", saved.Title);
        Assert.Empty(saved.Grants);
        Assert.False(saved.TelegramGroupSearchAllowed);
        Assert.Null(intent.FamilyKnowledgeConsentRevision);
        Assert.Equal(1, import.Files.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task Revoking_approval_or_changing_audience_during_download_blocks_the_family_write()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var import = await ImportHarness.CreateAsync(MenuPdf(), approveFamilyKnowledge: true);
        var f = import.Fixture;
        await import.ReceiveAsync(null, 441, filename: "Menú.pdf");
        import.Files.DuringOpen = async () =>
        {
            await SetCurrentDocumentAnswerConsent(f, false);
            await SetCurrentDocumentAnswerConsent(f, true);
        };
        await import.ProcessAsync();

        await import.ReceiveAsync(null, 442, filename: "Invitación.pdf", forwarded: true);
        import.Files.DuringOpen = () => { f.Bot.Count++; return Task.CompletedTask; };
        await import.ProcessAsync();
        f.Bot.Count--;

        await using var db = f.Open();
        Assert.Equal(2, import.Files.Calls);
        Assert.Empty(await db.Docs().Set<HouseholdDocument>().ToListAsync());
        Assert.Equal(2, await db.Set<TelegramDocumentImportRecord>().CountAsync(x => x.State == "Denied"));
        Assert.Empty(Directory.GetFiles(import.Root, "*", SearchOption.AllDirectories));
        Assert.Empty(f.Messages.Sent);
        Assert.False((await GetIntegration(f)).DocumentAnswers!.Enabled);
    }

    [TelegramPostgreSqlFact]
    public async Task Index_outage_keeps_the_automatic_PDF_available_to_its_readers()
    {
        if (!OperatingSystem.IsLinux()) return;
        var index = new PendingYaker { FailPublication = true };
        await using var import = await CreatePendingHarnessAsync(index);
        var f = import.Fixture;
        await import.ReceiveAsync("Menú de diciembre", 450);
        await import.ProcessAsync();

        await using var db = f.Open();
        var saved = await db.Docs().Set<HouseholdDocument>().SingleAsync();
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("Menú de diciembre", saved.Title);
        Assert.Equal("unavailable", intent.IndexState);
        Assert.Contains("búsqueda de contenido no está disponible", Assert.Single(f.Messages.Sent).Text);
        Assert.Equal(1, index.Publications);
        await using var reader = (await f.Query(new DownloadDocument.Query(f.FamilyId, f.MemberId, saved.Id.Value))).Content;
        using var buffer = new MemoryStream();
        await reader.CopyToAsync(buffer);
        Assert.Equal(import.Files.Bytes, buffer.ToArray());
    }
}
