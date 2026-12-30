using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Modules.Documents;
using System.Net;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Pending_caption_index_is_observed_without_web_confirmation_republication_or_new_receipt()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        var model = new TelegramFixtureConversation();
        await using var harness = await CreatePendingHarnessAsync(yaker, model: model);
        await EnableDocumentToolAsync(harness, model);

        await harness.ReceiveAsync("@fixture_bot /save_search MENÚ SINTÉTICO", 60);
        await harness.ProcessAsync();

        await using (var pendingDb = harness.Fixture.Open())
        {
            var pending = await pendingDb.Set<TelegramDocumentImportRecord>().SingleAsync();
            Assert.Equal("Delivered", pending.State);
            Assert.Equal("pending", pending.IndexState);
            Assert.Equal("pending", (await pendingDb.Docs().Set<DocumentContentIndex>().SingleAsync()).State);
        }
        Assert.Contains("sigue pendiente", Assert.Single(harness.Fixture.Messages.Sent).Text);

        await harness.ObserveIndexAsync();
        Assert.True(yaker.Observations > 6);
        yaker.Ready = true;
        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(10);
        await harness.ObserveIndexAsync();
        await harness.ObserveIndexAsync();

        await using var db = harness.Fixture.Open();
        var index = await db.Docs().Set<DocumentContentIndex>().SingleAsync();
        Assert.Equal("ready", index.State);
        Assert.Equal(1, yaker.Publications);
        Assert.Single(harness.Fixture.Messages.Sent);

        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(4);
        var group = harness.Answers;
        var execution = await group.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 62);
        Assert.True(await group.Produce(execution));
        await group.Deliver(execution);
        var reply = harness.Fixture.Messages.Sent.Last();
        Assert.Contains("Shared document results", reply.Text);
        Assert.Contains("lentejas", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pág. 1 · versión 1", reply.Text);
        Assert.Contains($"/documents/{index.DocumentId.Value:D}?revision=1&page=1", reply.Text);
        Assert.Equal(0, harness.Fixture.Assistant.Calls);

        var ready = await group.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 63);
        Assert.True(await group.Produce(ready));
        await harness.Fixture.Send(new SetDocumentReaders.Command(harness.Fixture.FamilyId, harness.Fixture.ManagerId,
            index.DocumentId.Value, 2, []));
        var sent = harness.Fixture.Messages.Sent.Count;
        await group.Deliver(ready);
        Assert.Equal(sent, harness.Fixture.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Revoking_caption_search_with_pending_index_prevents_background_observation()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        await using var harness = await CreatePendingHarnessAsync(yaker);

        await harness.ReceiveAsync("@fixture_bot /save_search MENÚ SINTÉTICO", 61);
        await harness.ProcessAsync();
        Guid document;
        await using (var pendingDb = harness.Fixture.Open())
        {
            document = (await pendingDb.Set<TelegramDocumentImportRecord>().SingleAsync()).DocumentId!.Value;
            // Legacy import-only search followed per-document consent. New family indexing is independent
            // of a Telegram channel, while current group disclosure is still fenced separately.
            await pendingDb.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE documents.household_documents SET is_family_document = false, share_with_whole_family = false WHERE id = {document}");
            await pendingDb.Database.ExecuteSqlInterpolatedAsync(
                $"UPDATE documents.household_document_content_index SET requires_telegram_search_consent = true WHERE document_id = {document}");
            await pendingDb.Docs().Set<DocumentIndexWork>().Where(x => x.DocumentId == new DocumentId(document)).ExecuteDeleteAsync();
        }

        await harness.Fixture.Send(new RevokeDocumentTelegramSearch.Command(harness.Fixture.FamilyId,
            harness.Fixture.ManagerId, document));
        var observations = yaker.Observations;
        yaker.Ready = true;
        await harness.ObserveIndexAsync();

        await using var db = harness.Fixture.Open();
        Assert.Equal("pending", (await db.Docs().Set<DocumentContentIndex>().SingleAsync()).State);
        Assert.Equal(observations, yaker.Observations);
        Assert.Equal(1, yaker.Publications);
        Assert.Single(harness.Fixture.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task Initial_publication_failure_leaves_the_original_and_offers_retry_without_promising_progress()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker { FailPublication = true };
        await using var harness = await CreatePendingHarnessAsync(yaker);

        await harness.ReceiveAsync("@fixture_bot /save_search Menú enero", 70);
        await harness.ProcessAsync();
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var import = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.NotNull(import.DocumentId);
        Assert.Equal("unavailable", import.IndexState);
        Assert.Equal(1, yaker.Publications);
        Assert.Equal(0, yaker.Observations);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Contains("PDF guardado", receipt.Text);
        Assert.Contains("sin subir el PDF otra vez", receipt.Text);
        Assert.DoesNotContain("sigue pendiente", receipt.Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Interrupted_first_submission_without_a_receipt_never_promises_pending_progress()
    {
        if (!OperatingSystem.IsLinux()) return;
        using var interrupted = new CancellationTokenSource();
        var yaker = new PendingYaker { BeforePublication = interrupted.Cancel };
        await using var harness = await CreatePendingHarnessAsync(yaker);

        await harness.ReceiveAsync("@fixture_bot /save_search Menú interrumpido", 72);
        await Assert.ThrowsAnyAsync<OperationCanceledException>(() => harness.ProcessAsync(interrupted.Token));
        Assert.Empty(harness.Fixture.Messages.Sent);
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var import = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("unavailable", import.IndexState);
        Assert.Equal("Delivered", import.State);
        Assert.Equal(1, yaker.Publications);
        Assert.Equal(0, yaker.Observations);
        Assert.Null((await db.Docs().Set<DocumentContentIndex>().SingleAsync()).OperationId);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Contains("PDF guardado", receipt.Text);
        Assert.DoesNotContain("sigue pendiente", receipt.Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Pdf_without_extractable_text_remains_openable_and_identifies_the_search_limit()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        await using var harness = await CreatePendingHarnessAsync(yaker, FakeFiles.MakePdf());

        await harness.ReceiveAsync("@fixture_bot /save_search Factura escaneada", 71);
        await harness.ProcessAsync();
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        var import = await db.Set<TelegramDocumentImportRecord>().SingleAsync();
        Assert.Equal("no_text", import.IndexState);
        Assert.NotNull(import.DocumentId);
        Assert.Equal(0, yaker.Publications);
        var receipt = Assert.Single(harness.Fixture.Messages.Sent);
        Assert.Contains("no contiene texto extraíble", receipt.Text);
        Assert.Contains($"/documents/{import.DocumentId:D}", receipt.Text);
        Assert.DoesNotContain("sigue pendiente", receipt.Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Fourth_operation_gets_a_turn_behind_three_slow_operations()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        await using var harness = await CreatePendingHarnessAsync(yaker);
        for (var i = 0; i < 4; i++)
        {
            await harness.ReceiveAsync($"@fixture_bot /save_search Menú {i}", 80 + i);
            await harness.ProcessAsync();
            harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(4);
        }

        // The order of never-observed documents is stable within a batch. Make every operation
        // ready only after the first sweep, including the one left outside that sweep.
        await harness.ObserveIndexAsync();
        var remaining = Assert.Single(yaker.Operations, x => yaker.ObservationCounts[x.Id] == 6);
        yaker.ReadyOperations.Add(remaining.Id);
        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(10);
        await harness.ObserveIndexAsync();

        await using var db = harness.Fixture.Open();
        var index = await db.Docs().Set<DocumentContentIndex>().SingleAsync(x => x.OperationId == remaining.Id);
        Assert.Equal("ready", index.State);
        Assert.Equal(7, yaker.ObservationCounts[remaining.Id]);
        Assert.Equal(4, yaker.Publications);
        Assert.Equal(4, harness.Fixture.Messages.Sent.Count);
    }

    [TelegramPostgreSqlFact]
    public async Task Admitted_index_survives_reverified_receiver_restart_and_import_expiry()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        var model = new TelegramFixtureConversation();
        await using var harness = await CreatePendingHarnessAsync(yaker, recoverAfterRestart: true, model: model);
        await EnableDocumentToolAsync(harness, model, issueReadGrant: false);
        var f = harness.Fixture;
        await harness.ReceiveAsync("@fixture_bot /save_search Menú anterior al reinicio", 90);
        await harness.ProcessAsync();

        await using var db = f.Open();
        var import = await db.Set<TelegramDocumentImportRecord>().AsNoTracking().SingleAsync();
        var pair = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        var read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda"], true, [], "Europe/Madrid", 1, true, read.Disclosures.Revision, true)));
        read = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var job = await f.Send(new CreateTelegramPublicationCommand(f.FamilyId, f.ManagerId,
            new("Día del Jersey horrible (sintético)", read.Grant!.Id, true, [], "Europe/Madrid", "09:00", "22:00", "08:00")));
        await f.Send(new EnableTelegramPublicationCommand(f.FamilyId, f.ManagerId, job.Id, new(1, read.Disclosures.Revision, true)));
        var fence = new DateOnly(2026, 12, 13);
        await db.Set<TelegramPublicationJobRecord>().Where(x => x.Id == job.Id)
            .ExecuteUpdateAsync(set => set.SetProperty(x => x.LocalDateFence, fence));
        var originalJob = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleAsync();
        var originalGrant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();

        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        var replacement = new TelegramProcessIdentity();
        TelegramStreamRecord lease;
        await using (var scope = f.Services.CreateAsyncScope())
            lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .AcquireAsync(TelegramDatabaseFixture.BotId, replacement.Id, default))!;
        Assert.Equal(pair.EvidenceEpoch + 1, lease.Epoch);
        Assert.NotEqual(import.ProcessOwnerId, lease.OwnerId);
        Assert.Equal("RecoveryPending", (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).State);
        var group = new TelegramAnswerHarness(f, lease);
        await group.Process([]);
        await using (var scope = f.Services.CreateAsyncScope())
            await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
                .RevalidateAsync(TelegramDatabaseFixture.BotId, replacement.Id, lease.Epoch, default);

        var reverified = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal("Verified", reverified.State);
        Assert.Equal(pair.Generation, reverified.Generation);
        Assert.Equal(pair.AttestedBindingIdsJson, reverified.AttestedBindingIdsJson);
        Assert.Equal(lease.Epoch, reverified.EvidenceEpoch);

        // Model normal polls and lease renewals until the import window has expired.
        while (f.Clock.Now.UtcDateTime <= import.ExpiresAtUtc)
        {
            f.Clock.Now = f.Clock.Now.AddSeconds(45);
            await using var scope = f.Services.CreateAsyncScope();
            Assert.Equal(1, await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
                .RenewAsync(lease.BotId, lease.OwnerId, lease.Epoch, default));
            await group.Process([]);
        }

        Assert.Equal("pending", (await db.Docs().Set<DocumentContentIndex>().AsNoTracking().SingleAsync()).State);
        yaker.Ready = true;
        await harness.ObserveIndexAsync();
        Assert.Equal("ready", (await db.Docs().Set<DocumentContentIndex>().AsNoTracking().SingleAsync()).State);
        Assert.Equal(1, yaker.Publications);
        Assert.Equal(1, harness.Files.Calls);
        Assert.Single(f.Messages.Sent);

        var execution = await group.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 91);
        await using (var produce = f.Services.CreateAsyncScope())
            Assert.True(await ActivatorUtilities.CreateInstance<TelegramAnswerExecution>(produce.ServiceProvider, replacement)
                .ProduceAsync(execution, default));
        await using (var deliver = f.Services.CreateAsyncScope())
            await ActivatorUtilities.CreateInstance<TelegramResultDelivery>(deliver.ServiceProvider, replacement)
                .DeliverAsync(execution, default);
        Assert.Contains($"/documents/{import.DocumentId:D}?revision=1&page=1", f.Messages.Sent.Last().Text);
        var currentJob = await db.Set<TelegramPublicationJobRecord>().AsNoTracking().SingleAsync();
        var currentGrant = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        Assert.Equal(originalJob.Id, currentJob.Id);
        Assert.Equal(originalJob.Revision, currentJob.Revision);
        Assert.Equal("Enabled", currentJob.State);
        Assert.Equal(fence, currentJob.LocalDateFence);
        Assert.Equal(originalGrant.Id, currentGrant.Id);
        Assert.Equal(originalGrant.Revision, currentGrant.Revision);
        Assert.Equal(originalGrant.ExpiresAtUtc, currentGrant.ExpiresAtUtc);
        Assert.Null(currentGrant.RevokedAtUtc);
    }

    [TelegramPostgreSqlFact]
    public async Task Withdrawal_while_observing_wins_and_future_sweeps_cannot_readmit_the_index()
    {
        if (!OperatingSystem.IsLinux()) return;
        var yaker = new PendingYaker();
        await using var harness = await CreatePendingHarnessAsync(yaker);
        await harness.ReceiveAsync("@fixture_bot /save_search Menú para retirar", 92);
        await harness.ProcessAsync();
        await using var db = harness.Fixture.Open();
        var index = await db.Docs().Set<DocumentContentIndex>().AsNoTracking().SingleAsync();

        var awaiting = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        var resume = new TaskCompletionSource(TaskCreationOptions.RunContinuationsAsynchronously);
        yaker.BeforeObservationReturns = async () =>
        {
            awaiting.TrySetResult();
            await resume.Task.WaitAsync(TimeSpan.FromSeconds(10));
        };
        yaker.Ready = true;
        var observation = harness.ObserveIndexAsync();
        await awaiting.Task.WaitAsync(TimeSpan.FromSeconds(10));
        var withdrawal = harness.Fixture.Send(new SetDocumentContentIndex.Command(
            harness.Fixture.FamilyId, harness.Fixture.ManagerId, index.DocumentId.Value, false));
        resume.TrySetResult();
        await Task.WhenAll(observation, withdrawal);
        var observations = yaker.Observations;
        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddMinutes(1);
        await harness.ObserveIndexAsync();

        Assert.Equal("disabled", (await db.Docs().Set<DocumentContentIndex>().AsNoTracking().SingleAsync()).State);
        Assert.Equal(observations, yaker.Observations);
        Assert.Equal(1, yaker.Publications);
        Assert.Single(harness.Fixture.Messages.Sent);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private static Task<ImportHarness> CreatePendingHarnessAsync(IYakerClient index, byte[]? pdf = null,
        bool recoverAfterRestart = false, TelegramFixtureConversation? model = null)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        return ImportHarness.CreateAsync(pdf ?? MenuPdf(), config, services =>
        {
            model?.Register(services);
            services.AddSingleton(index);
            services.AddScoped<TelegramGroupDocumentAnswers>();
            services.AddScoped<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        }, recoverAfterRestart, approveFamilyKnowledge: true);
    }

    private sealed class PendingYaker : IYakerClient
    {
        public bool Ready { get; set; }
        public bool FailPublication { get; init; }
        public Action? BeforePublication { get; init; }
        public Func<Task>? BeforeObservationReturns { get; set; }
        public int Publications { get; private set; }
        public int Observations => ObservationCounts.Values.Sum();
        public List<YakerOperation> Operations { get; } = [];
        public HashSet<Guid> ReadyOperations { get; } = [];
        public Dictionary<Guid, int> ObservationCounts { get; } = [];

        public Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication, CancellationToken cancellationToken = default)
        {
            Publications++;
            BeforePublication?.Invoke();
            cancellationToken.ThrowIfCancellationRequested();
            if (FailPublication) throw new YakerRequestException(HttpStatusCode.ServiceUnavailable, "embeddings_unavailable", true);
            var operation = new YakerOperation(Guid.NewGuid(), sourceKey, publication.Revision, "pending", null, null);
            Operations.Add(operation);
            ObservationCounts.Add(operation.Id, 0);
            return Task.FromResult(operation);
        }

        public async Task<YakerOperation> GetOperationAsync(Guid operationId, CancellationToken cancellationToken = default)
        {
            ObservationCounts[operationId]++;
            if (BeforeObservationReturns is not null) await BeforeObservationReturns();
            var operation = Operations.Single(x => x.Id == operationId);
            return Ready || ReadyOperations.Contains(operationId)
                ? operation with { State = "ready", ActiveRevision = operation.Revision }
                : operation;
        }

        public Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit,
            IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken cancellationToken = default)
        {
            if (sourceRevisions.Count == 0) return Task.FromResult<IReadOnlyList<YakerPassage>>([]);
            Assert.True(Ready);
            var pair = Assert.Single(sourceRevisions);
            var operation = Assert.Single(Operations);
            Assert.Equal(operation.SourceKey, pair.SourceKey);
            Assert.Equal(operation.Revision, pair.Revision);
            return Task.FromResult<IReadOnlyList<YakerPassage>>(
                [new("Lunes: lentejas, arroz y pera.", pair.SourceKey, pair.Revision, null, 1, 1)]);
        }

        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task WithdrawAsync(string sourceKey, string expectedRevision, CancellationToken cancellationToken = default)
        {
            Assert.Contains(Operations, x => x.SourceKey == sourceKey && x.Revision == expectedRevision);
            return Task.CompletedTask;
        }

        public Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
