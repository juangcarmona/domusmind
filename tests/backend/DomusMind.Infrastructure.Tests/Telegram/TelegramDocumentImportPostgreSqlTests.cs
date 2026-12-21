using System.Runtime.Versioning;
using System.Text.Json;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Documents;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using UglyToad.PdfPig.Writer;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Foreign_and_passive_attachments_are_ignored_and_a_member_can_share_a_pdf_once()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 10, mention: false);
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 11, forwarded: true);
        await harness.ReceiveAsync("@fixture_bot guarda para la familia: Ignorar", 12, senderId: 11110);
        await harness.ProcessAsync();
        Assert.Equal(0, harness.Files.Calls);
        Assert.Empty(harness.Fixture.Messages.Sent);

        const string caption = "@fixture_bot guarda y permite buscar para la familia: MENÚ SINTÉTICO";
        await harness.ReceiveAsync(caption, 13);
        await harness.ReceiveAsync(caption, 13);
        await harness.ProcessAsync();
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var document = await db.Set<HouseholdDocument>().SingleAsync();
        var revision = Assert.Single(document.Revisions);
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("MENÚ SINTÉTICO", document.Title);
        Assert.Equal(harness.Fixture.ManagerPersonId, document.OwnerId.Value);
        Assert.Single(document.Grants);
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
        Assert.Contains("búsqueda de contenido sigue pendiente", receipt.Text);
        await using var readerPdf = (await harness.Fixture.Query(new DownloadDocumentQuery(harness.Fixture.FamilyId,
            harness.Fixture.MemberId, document.Id.Value))).Content;
        using var buffer = new MemoryStream();
        await readerPdf.CopyToAsync(buffer);
        Assert.Equal(harness.Files.Bytes, buffer.ToArray());
    }

    [TelegramPostgreSqlFact]
    public async Task Audience_changes_before_or_during_download_leave_no_document_or_receipt()
    {
        if (!OperatingSystem.IsLinux()) return;
        await using var harness = await ImportHarness.CreateAsync();
        const string caption = "@fixture_bot guarda para la familia: PRUEBA DE REVOCACIÓN";
        await harness.ReceiveAsync(caption, 20);
        harness.Fixture.Bot.Count = 4;
        await harness.ProcessAsync();
        Assert.Equal(0, harness.Files.Calls);

        harness.Fixture.Bot.Count = 3;
        await harness.ReceiveAsync(caption, 21);
        harness.Files.DuringOpen = async () => await harness.Fixture.Send(
            new RevokeTelegramIdentityCommand(harness.Fixture.FamilyId, harness.Fixture.MemberId));
        await harness.ProcessAsync();
        Assert.Equal(1, harness.Files.Calls);
        await using var db = harness.Fixture.Open();
        Assert.Empty(await db.Set<HouseholdDocument>().ToListAsync());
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
        var imported = await db.Set<HouseholdDocument>().SingleAsync();
        Assert.Single(imported.Revisions);
        Assert.Empty(imported.Grants);
        Assert.Null(imported.TelegramPairingId);
        Assert.False(imported.TelegramGroupSearchAllowed);
        Assert.Equal("ReceiptUncertain", (await db.Set<TelegramDocumentImportRecord>().SingleAsync()).State);
        Assert.Equal(1, harness.Files.Calls);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.DoesNotContain(imported.Title, receipt.Text);
        var denied = await Assert.ThrowsAsync<DocumentException>(() => harness.Fixture.Query(new DownloadDocumentQuery(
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
            Assert.Empty(await db.Set<HouseholdDocument>().ToListAsync());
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
            Assert.Single((await db.Set<HouseholdDocument>().SingleAsync()).Revisions);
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
        await using var harness = await ImportHarness.CreateAsync();
        int observations = 0;
        harness.Fixture.Bot.DuringCount = async () =>
        {
            if (++observations == 3)
                await harness.Fixture.Send(new RevokeTelegramIdentityCommand(harness.Fixture.FamilyId, harness.Fixture.MemberId));
        };

        await harness.ReceiveAsync("@fixture_bot guarda para la familia: MENÚ SINTÉTICO", 50);
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var document = await db.Set<HouseholdDocument>().SingleAsync();
        Assert.Single(document.Revisions);
        var intent = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal(document.Id.Value, intent.DocumentId);
        Assert.Equal("ReceiptSuppressed", intent.State);
        Assert.Empty(harness.Fixture.Messages.Sent);
    }

    private sealed class ImportHarness(TelegramDatabaseFixture fixture, TelegramStreamRecord lease, string root,
        FakeFiles files, CommitControl commit) : IAsyncDisposable
    {
        public TelegramDatabaseFixture Fixture => fixture;
        public string Root => root;
        public FakeFiles Files => files;
        public CommitControl Commit => commit;

        [SupportedOSPlatform("linux")]
        public static async Task<ImportHarness> CreateAsync()
        {
            var volume = Path.Combine(Path.GetTempPath(), $"dm-import-{Guid.NewGuid():N}");
            Directory.CreateDirectory(volume, UnixFileMode.UserRead | UnixFileMode.UserWrite | UnixFileMode.UserExecute);
            var files = new FakeFiles();
            var commit = new CommitControl();
            var fixture = await TelegramDatabaseFixture.CreateAsync(configure: services =>
            {
                services.AddSingleton<IConfiguration>(new ConfigurationBuilder().Build());
                services.AddSingleton<ITelegramDocumentFiles>(files);
                services.AddSingleton<ITelegramPublicLinks>(new DocumentLinks());
                services.AddSingleton<IDocumentStorage>(new PrivateDocumentVolume(Options.Create(
                    new DocumentPilotOptions { SyntheticPilotEnabled = true, PilotRoot = volume })));
                services.AddScoped<TelegramDocumentImports>();
                services.AddScoped<TelegramDocumentImportDelivery>();
                services.AddScoped<ITelegramDocumentImportFence, TelegramDocumentImportFence>();
                services.AddScoped<IDocumentWriteLock>(sp => new FaultableWriteLock(
                    new DocumentWriteLock(sp.GetRequiredService<DomusMindDbContext>()), commit));
                services.AddScoped<IEventLogWriter, EventLogWriter>();
            });

            await fixture.Pair();
            await using var scope = fixture.Services.CreateAsyncScope();
            var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .AcquireAsync(TelegramDatabaseFixture.BotId, fixture.Process.Id, default))!;
            var first = await fixture.Bind(fixture.ManagerId);
            var second = await fixture.Bind(fixture.MemberId, TelegramDatabaseFixture.HumanId + 1);
            fixture.Stream.Snapshot = new(true, lease.Epoch);
            fixture.Bot.Count = 3;
            Assert.Equal("Verified", (await fixture.Send(new AttestTelegramAudienceCommand(fixture.FamilyId,
                fixture.ManagerId, [first, second]))).State);
            return new ImportHarness(fixture, lease, volume, files, commit);
        }

        public async Task ReceiveAsync(string caption, long id, bool mention = true, bool forwarded = false,
            long senderId = TelegramDatabaseFixture.HumanId)
        {
            var message = new Dictionary<string, object>
            {
                ["chat"] = new { id = TelegramDatabaseFixture.ChatId, type = "supergroup" },
                ["from"] = new { id = senderId, is_bot = false },
                ["message_id"] = id,
                ["date"] = fixture.Clock.Now.ToUnixTimeSeconds(),
                ["document"] = new { file_id = "synthetic-file_1", file_size = Files.Bytes.Length },
                ["caption"] = caption,
            };
            if (mention) message["caption_entities"] = new[] { new { type = "mention", offset = 0, length = 12 } };
            if (forwarded) message["forward_origin"] = new { type = "hidden_user" };
            var raw = JsonSerializer.SerializeToElement(new { update_id = id, message });
            var bot = new TelegramBotIdentity(TelegramDatabaseFixture.BotId, "fixture_bot");
            await using var scope = fixture.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(bot, lease.OwnerId, lease.Epoch,
                TelegramMentionFilter.Normalize([raw], bot, allowPdfImports: true), default);
        }

        public async Task ProcessAsync()
        {
            await using var scope = fixture.Services.CreateAsyncScope();
            await scope.ServiceProvider.GetRequiredService<TelegramDocumentImportDelivery>().ProcessOneAsync(default);
        }

        public async ValueTask DisposeAsync()
        {
            await fixture.DisposeAsync();
            Directory.Delete(root, recursive: true);
        }
    }

    private sealed class FakeFiles : ITelegramDocumentFiles
    {
        public bool ImportsEnabled => true;
        public int Calls { get; private set; }
        public Func<Task>? DuringOpen { get; set; }
        public byte[] Bytes { get; } = MakePdf();

        public async Task<TelegramDocumentDownload> OpenAsync(long botId, string fileId, long length, CancellationToken ct)
        {
            Calls++;
            if (DuringOpen is not null) await DuringOpen();
            return new(new MemoryStream(Bytes));
        }

        private static byte[] MakePdf()
        {
            var builder = new PdfDocumentBuilder();
            builder.AddPage(595, 842);
            return builder.Build();
        }
    }

    private sealed class DocumentLinks : ITelegramPublicLinks
    {
        public string? InboxCaptureUrl => null;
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
