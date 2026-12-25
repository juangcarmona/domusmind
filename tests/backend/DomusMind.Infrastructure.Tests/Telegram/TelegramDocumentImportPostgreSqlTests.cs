using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.Integrations.Knowledge;
using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.DependencyInjection.Extensions;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig.Writer;
using UglyToad.PdfPig.Core;
using UglyToad.PdfPig.Fonts.Standard14Fonts;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Foreign_and_passive_attachments_are_ignored_and_a_member_can_share_a_pdf_once()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync(configure: AddFamilyIntakeApproval);
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 10, mention: false);
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 11, forwarded: true);
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 12, senderId: 11110);
        await harness.ProcessAsync();
        Assert.Equal(0, harness.Files.Calls);
        Assert.Empty(harness.Fixture.Messages.Sent);
        await SetCurrentDocumentAnswerConsent(harness.Fixture, true);

        const string caption = "@fixture_bot guarda y permite buscar para la familia: MENÚ SINTÉTICO";
        await harness.ReceiveAsync(caption, 13);
        await harness.ReceiveAsync(caption, 13);
        await harness.ProcessAsync();
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var document = await db.Docs().Set<HouseholdDocument>().SingleAsync();
        var revision = Assert.Single(document.Revisions);
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("MENÚ SINTÉTICO", document.Title);
        Assert.Equal(harness.Fixture.ManagerPersonId, document.OwnerId.Value);
        Assert.True(document.IsFamilyDocument);
        Assert.True(document.ShareWithWholeFamily);
        Assert.Empty(document.Grants);
        Assert.Equal(intent.PairingId, document.TelegramPairingId);
        Assert.Equal(intent.PairingGeneration, document.TelegramPairingGeneration);
        Assert.Equal(revision.Id, document.TelegramShareFileRevisionId);
        Assert.True(document.TelegramGroupSearchAllowed);
        Assert.Equal("Delivered", intent.State);
        Assert.Equal("unavailable", intent.IndexState);
        Assert.Equal(1, harness.Files.Calls);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Contains($"/documents/{document.Id.Value:D}", receipt.Text);
        Assert.DoesNotContain(document.Title, receipt.Text);
        Assert.Contains("búsqueda de contenido no está disponible", receipt.Text);
        Assert.Contains("sin subir el PDF otra vez", receipt.Text);
        Assert.DoesNotContain("sigue pendiente", receipt.Text);
        await using var readerPdf = (await harness.Fixture.Query(new DownloadDocument.Query(harness.Fixture.FamilyId,
            harness.Fixture.MemberId, document.Id.Value))).Content;
        using var buffer = new MemoryStream();
        await readerPdf.CopyToAsync(buffer);
        Assert.Equal(harness.Files.Bytes, buffer.ToArray());
    }

    [TelegramPostgreSqlFact]
    public async Task Audience_changes_before_or_during_download_leave_no_document_or_receipt()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync(approveFamilyKnowledge: true);
        const string caption = "@fixture_bot guarda para la familia: PRUEBA DE REVOCACIÓN";
        await harness.ReceiveAsync(caption, 20);
        harness.Fixture.Bot.Count = 4;
        await harness.ProcessAsync();
        Assert.Equal(0, harness.Files.Calls);

        harness.Fixture.Bot.Count = 3;
        await SetCurrentDocumentAnswerConsent(harness.Fixture, true);
        await harness.ReceiveAsync(caption, 21);
        harness.Files.DuringOpen = async () => await harness.Fixture.Send(
            new RevokeTelegramIdentityCommand(harness.Fixture.FamilyId, harness.Fixture.MemberId));
        await harness.ProcessAsync();
        Assert.Equal(1, harness.Files.Calls);
        await using var db = harness.Fixture.Open();
        Assert.Empty(await db.Docs().Set<HouseholdDocument>().ToListAsync());
        Assert.Empty(harness.Fixture.Messages.Sent);
        Assert.Empty(Directory.GetFiles(harness.Root, "*", SearchOption.AllDirectories));
    }

    [TelegramPostgreSqlFact]
    public async Task Lost_commit_acknowledgement_and_uncertain_receipt_do_not_duplicate_a_private_import()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        harness.Commit.LoseAcknowledgement = true;
        harness.Fixture.Messages.Result = new("Uncertain", "synthetic_transport_ambiguous");
        const string caption = "@fixture_bot guarda en privado: CONTRATO SINTÉTICO";
        await harness.ReceiveAsync(caption, 30);
        await harness.ProcessAsync();
        await harness.ProcessAsync();
        await harness.ReceiveAsync(caption, 30);
        await harness.ProcessAsync();
        await using var db = harness.Fixture.Open();
        var imported = await db.Docs().Set<HouseholdDocument>().SingleAsync();
        Assert.Single(imported.Revisions);
        Assert.Empty(imported.Grants);
        Assert.Null(imported.TelegramPairingId);
        Assert.False(imported.TelegramGroupSearchAllowed);
        Assert.Equal("ReceiptUncertain", (await db.Set<TelegramDocumentImportRecord>().SingleAsync()).State);
        Assert.Equal(1, harness.Files.Calls);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.DoesNotContain(imported.Title, receipt.Text);
        var denied = await Assert.ThrowsAsync<DocumentException>(() => harness.Fixture.Query(new DownloadDocument.Query(
            harness.Fixture.FamilyId, harness.Fixture.MemberId, imported.Id.Value)));
        Assert.Equal(404, denied.Status);
    }

    [TelegramPostgreSqlFact]
    public async Task A_rollback_after_promotion_has_no_success_receipt_and_a_fresh_scope_can_recover()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        harness.Commit.RollBack = true;
        await harness.ReceiveAsync("@fixture_bot guarda en privado: FACTURA SINTÉTICA", 40);
        await harness.ProcessAsync();
        await using (var db = harness.Fixture.Open())
        {
            Assert.Empty(await db.Docs().Set<HouseholdDocument>().ToListAsync());
            var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
            Assert.Equal("Saving", intent.State);
            Assert.NotNull(intent.Payload);
        }
        Assert.Empty(harness.Fixture.Messages.Sent);
        Assert.Single(Directory.GetFiles(harness.Root, "*.pdf", SearchOption.AllDirectories));
        harness.Commit.RollBack = false;
        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(76);
        await harness.ProcessAsync();
        await using (var db = harness.Fixture.Open())
        {
            Assert.Single((await db.Docs().Set<HouseholdDocument>().SingleAsync()).Revisions);
            var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
            Assert.Equal("Delivered", intent.State);
            Assert.Equal(2, intent.SaveAttempts);
            Assert.Null(intent.Payload);
        }
        Assert.Single(harness.Fixture.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Audience_change_after_commit_suppresses_the_receipt_and_keeps_custody()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync(approveFamilyKnowledge: true);
        int observations = 0;
        harness.Fixture.Bot.DuringCount = async () =>
        {
            if (++observations == 3)
                await harness.Fixture.Send(new RevokeTelegramIdentityCommand(harness.Fixture.FamilyId, harness.Fixture.MemberId));
        };

        await harness.ReceiveAsync("@fixture_bot guarda para la familia: MENÚ SINTÉTICO", 50);
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var document = await db.Docs().Set<HouseholdDocument>().SingleAsync();
        Assert.Single(document.Revisions);
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal(document.Id.Value, intent.DocumentId);
        Assert.Equal("ReceiptSuppressed", intent.State);
        Assert.Empty(harness.Fixture.Messages.Sent);
    }

    [DocumentContentPilotFact]
    public async Task CaptionSavesAndIndexesMenuThenVerifiedGroupCanAskWithAnExactCitation()
    {
        if (!OperatingSystem.IsLinux()) return;
        var configuration = new ConfigurationBuilder().AddEnvironmentVariables().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        await using var harness = await ImportHarness.CreateAsync(MenuPdf(), configuration, services =>
        {
            services.AddYakerIntegration(configuration);
            services.AddScoped<TelegramGroupDocumentAnswers>();
            services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        }, approveFamilyKnowledge: true);
        var f = harness.Fixture;
        await harness.ReceiveAsync("@fixture_bot guarda y permite buscar para la familia: Menú del colegio", 150);
        await harness.ProcessAsync();

        DocumentId imported;
        await using (var db = f.Open())
        {
            var document = await db.Docs().Set<HouseholdDocument>().SingleAsync();
            Assert.True(document.TelegramGroupSearchAllowed);
            var expected = document.Revisions.Single();
            Assert.Equal(expected.Id, document.TelegramShareFileRevisionId);
            imported = document.Id;
        }

        try
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(45));
            while (!await IsReady(f, imported, timeout.Token))
            {
                await Task.Delay(TimeSpan.FromMilliseconds(300), timeout.Token);
                await harness.ObserveIndexAsync();
            }

            var h = harness.Answers;
            var execution = await h.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 151);
            Assert.True(await h.Produce(execution));
            await h.Deliver(execution);
            var reply = f.Messages.Sent.Last();
            Assert.Equal(20, reply.Reply);
            Assert.Contains("Herd · Documentos", reply.Text);
            Assert.Contains("lentejas", reply.Text, StringComparison.OrdinalIgnoreCase);
            Assert.Contains("pág. 1 · versión 1", reply.Text);
            Assert.Contains($"/documents/{imported.Value:D}?revision=1&page=1", reply.Text);
            Assert.Equal(0, f.Assistant.Calls);

            var pending = await h.Mention("@fixture_bot ¿Qué hay para comer en el menú?", 152);
            Assert.True(await h.Produce(pending));
            await f.Send(new SetDocumentReaders.Command(f.FamilyId, f.ManagerId, imported.Value, 2, []));
            var sent = f.Messages.Sent.Count;
            await h.Deliver(pending);
            Assert.Equal(sent, f.Messages.Sent.Count);
        }
        finally
        {
            await f.Send(new SetDocumentContentIndex.Command(f.FamilyId, f.ManagerId, imported.Value, false));
        }
    }

    private static async Task<bool> IsReady(TelegramDatabaseFixture fixture, DocumentId id, CancellationToken ct)
    {
        await using var db = fixture.Open();
        return await db.Docs().Set<DocumentContentIndex>().AnyAsync(item => item.DocumentId == id && item.State == "ready", ct);
    }

    private static byte[] MenuPdf()
    {
        var builder = new PdfDocumentBuilder();
        var font = builder.AddStandard14Font(Standard14Font.Helvetica);
        var page = builder.AddPage(595, 842);
        page.AddText("Lunes: lentejas, arroz y pera.", 16, new PdfPoint(50, 760), font);
        return builder.Build();
    }

    private static void AddFamilyIntakeApproval(IServiceCollection services)
    {
        services.TryAddScoped<TelegramGroupDocumentAnswers>();
        services.TryAddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
        services.TryAddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        services.TryAddScoped<ManageDocumentContentIndex>();
        services.TryAddScoped<DocumentKnowledgeWork>();
        services.TryAddScoped<IDocumentFamilyIndexEnroller>(provider => provider.GetRequiredService<DocumentKnowledgeWork>());
        services.TryAddSingleton<IHerdDocumentAnswersClient>(new GroupAnswerHerd(input =>
        {
            var evidence = Assert.Single(input.Evidence);
            return Task.FromResult<HerdDocumentAnswer?>(ExtractiveAnswer(evidence.Id, "Lunes: lentejas"));
        }));
    }

    private sealed class ImportHarness(TelegramDatabaseFixture fixture, TelegramStreamRecord lease, string root,
        FakeFiles files, CommitControl commit) : IAsyncDisposable
    {
        public TelegramDatabaseFixture Fixture => fixture;
        public string Root => root;
        public FakeFiles Files => files;
        public CommitControl Commit => commit;
        public TelegramAnswerHarness Answers => new(fixture, lease);

        [SupportedOSPlatform("linux")]
        public static async Task<ImportHarness> CreateAsync(byte[]? pdf = null, IConfiguration? configuration = null,
            Action<IServiceCollection>? configure = null, bool recoverAfterRestart = false, bool approveFamilyKnowledge = false)
        {
            var volume = Path.Combine(Path.GetTempPath(), $"dm-import-{Guid.NewGuid():N}");
            Directory.CreateDirectory(volume, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var files = new FakeFiles { Bytes = pdf ?? FakeFiles.MakePdf() };
            var commit = new CommitControl();
            var fixture = await TelegramDatabaseFixture.CreateAsync(recoverAfterRestart ? new FakeTelegramUpdates() : null, configure: services =>
            {
                services.AddSingleton<IConfiguration>(configuration ?? new ConfigurationBuilder().Build());
                services.AddSingleton<ITelegramDocumentFiles>(files);
                services.AddSingleton<ITelegramPublicLinks>(new DocumentLinks());
                services.AddSingleton<IDocumentStorage>(new PrivateDocumentVolume(Options.Create(
                    new DocumentPilotOptions { SyntheticPilotEnabled = true, PilotRoot = volume })));
                services.AddScoped<TelegramDocumentImports>();
                services.AddScoped<TelegramDocumentImportDelivery>();
                services.AddScoped<DocumentIndexObserver>();
                services.AddScoped<ITelegramDocumentImportFence, TelegramDocumentImportFence>();
                services.AddScoped<IDocumentWriteLock>(sp => new FaultableWriteLock(
                    new DocumentWriteLock(sp.GetRequiredService<DomusMindDbContext>(),
                        sp.GetRequiredService<DomusMind.Modules.Documents.Persistence.DocumentsDbContext>()), commit));
                services.AddScoped<IEventLogWriter, EventLogWriter>();
                configure?.Invoke(services);
                if (approveFamilyKnowledge) AddFamilyIntakeApproval(services);
            }, recoverAfterRestart: recoverAfterRestart);

            await fixture.Pair();
            await using var scope = fixture.Services.CreateAsyncScope();
            var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .AcquireAsync(TelegramDatabaseFixture.BotId, fixture.Process.Id, default))!;
            if (recoverAfterRestart) await new TelegramAnswerHarness(fixture, lease).Process([]);
            var first = await fixture.Bind(fixture.ManagerId);
            var second = await fixture.Bind(fixture.MemberId, TelegramDatabaseFixture.HumanId + 1);
            fixture.Stream.Snapshot = new(true, lease.Epoch);
            fixture.Bot.Count = 3;
            Assert.Equal("Verified", (await fixture.Send(new AttestTelegramAudienceCommand(fixture.FamilyId,
                fixture.ManagerId, [first, second]))).State);
            if (approveFamilyKnowledge)
                Assert.Equal("Enabled", (await SetCurrentDocumentAnswerConsent(fixture, true)).State);
            return new ImportHarness(fixture, lease, volume, files, commit);
        }

        public async Task ReceiveAsync(string? caption, long id, bool mention = true, bool forwarded = false,
            long senderId = TelegramDatabaseFixture.HumanId, string mimeType = "application/pdf",
            string? filename = null, bool botSender = false, long? messageId = null, bool automaticForward = false,
            bool forwardedFromBot = false, bool asText = false)
        {
            var message = new Dictionary<string, object>
            {
                ["chat"] = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
                ["from"] = new { id = senderId, is_bot = botSender },
                ["message_id"] = messageId ?? id,
                ["date"] = fixture.Clock.Now.ToUnixTimeSeconds(),
            };
            if (!asText)
                message["document"] = new { file_id = "synthetic-file_1", file_size = Files.Bytes.Length, mime_type = mimeType, file_name = filename };
            if (caption is not null)
            {
                message[asText ? "text" : "caption"] = caption;
                var offset = caption.IndexOf("@fixture_bot", StringComparison.Ordinal);
                if (mention && offset >= 0)
                    message[asText ? "entities" : "caption_entities"] = new[] { new { type = "mention", offset, length = 12 } };
            }
            if (forwarded) message["forward_origin"] = new { type = "hidden_user" };
            if (forwardedFromBot) message["forward_origin"] = new { type = "user", sender_user = new { is_bot = true } };
            if (automaticForward) message["is_automatic_forward"] = true;
            var raw = JsonSerializer.SerializeToElement(new { update_id = id, message });
            var bot = new TelegramBotIdentity(TelegramDatabaseFixture.BotId, "fixture_bot");
            await using var scope = fixture.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(bot, lease.OwnerId, lease.Epoch,
                TelegramMentionFilter.Normalize([raw], bot, allowPdfImports: Files.ImportsEnabled, allowPdfHelp: true), default);
        }

        public async Task ProcessAsync(CancellationToken ct = default)
        {
            await using var scope = fixture.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TelegramDocumentImportDelivery>().ProcessOneAsync(ct);
        }

        public async Task ObserveIndexAsync()
        {
            await using var scope = fixture.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<DocumentIndexObserver>().ObserveBatchAsync(default);
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.DisposeAsync();
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class FakeFiles : ITelegramDocumentFiles
    {
        public bool ImportsEnabled { get; set; } = true;
        public int Calls { get; private set; }
        public Func<Task>? DuringOpen { get; set; }
        public required byte[] Bytes { get; init; }

        public async Task<TelegramDocumentDownload> OpenAsync(long botId, string fileId, long length, CancellationToken ct)
        {
            Calls++;
            if (DuringOpen is not null) await DuringOpen();
            return new(new MemoryStream(Bytes));
        }

        public static byte[] MakePdf()
        {
            var builder = new PdfDocumentBuilder();
            builder.AddPage(595, 842);
            return builder.Build();
        }
    }

    private sealed class DocumentLinks : ITelegramPublicLinks
    {
        public string? InboxCaptureUrl => "https://application.example.invalid/inbox";
        public string? DocumentUrl(Guid documentId) => $"https://application.example.invalid/documents/{documentId:D}";
    }

    private sealed class CommitControl
    {
        public bool RollBack { get; set; }
        public bool LoseAcknowledgement { get; set; }
    }

    private sealed class FaultableWriteLock(IDocumentWriteLock actual, CommitControl control) : IDocumentWriteLock
    {
        public async Task<IDocumentWriteTransaction> BeginAsync(Guid familyId, CancellationToken ct) =>
            new Transaction(await actual.BeginAsync(familyId, ct), control);

        public Task FenceActorAsync(Guid familyId, Guid userId, CancellationToken ct) => actual.FenceActorAsync(familyId, userId, ct);

        private sealed class Transaction(IDocumentWriteTransaction actual, CommitControl control) : IDocumentWriteTransaction
        {
            public async Task CommitAsync(CancellationToken ct)
            {
                if (control.RollBack) throw new IOException("Synthetic failure before the database commit.");
                await actual.CommitAsync(ct);
                if (control.LoseAcknowledgement) throw new IOException("Synthetic lost database acknowledgement.");
            }

            public ValueTask DisposeAsync() => actual.DisposeAsync();
        }
    }
}
