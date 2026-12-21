using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Features.Documents;
using DomusMind.Infrastructure.Documents;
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
        await using var harness = await CreatePendingHarnessAsync(yaker);

        await harness.ReceiveAsync("@fixture_bot guarda y permite buscar para la familia: MENÚ SINTÉTICO", 60);
        await harness.ProcessAsync();

        await using (var pendingDb = harness.Fixture.Open())
        {
            var pending = await pendingDb.Set<TelegramDocumentImportRecord>().SingleAsync();
            Assert.Equal("Delivered", pending.State);
            Assert.Equal("pending", pending.IndexState);
            Assert.Equal("pending", (await pendingDb.Set<DocumentContentIndex>().SingleAsync()).State);
        }

        await harness.ProcessAsync();
        Assert.True(yaker.Observations > 6);
        yaker.Ready = true;
        await harness.ProcessAsync();
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        Assert.Equal("ready", (await db.Set<TelegramDocumentImportRecord>().SingleAsync()).IndexState);
        var index = await db.Set<DocumentContentIndex>().SingleAsync();
        Assert.Equal("ready", index.State);
        Assert.Equal(1, yaker.Publications);
        Assert.Single(harness.Fixture.Messages.Sent);

        harness.Fixture.Clock.Now = harness.Fixture.Clock.Now.AddSeconds(4);
        var group = harness.Answers;
        var execution = await group.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 62);
        Assert.True(await group.Produce(execution));
        await group.Deliver(execution);
        var reply = harness.Fixture.Messages.Sent.Last();
        Assert.Contains("DomusMind · Documentos", reply.Text);
        Assert.Contains("lentejas", reply.Text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pág. 1 · versión 1", reply.Text);
        Assert.Contains($"/documents/{index.DocumentId.Value:D}?revision=1&page=1", reply.Text);
        Assert.Equal(0, harness.Fixture.Assistant.Calls);

        var ready = await group.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 63);
        Assert.True(await group.Produce(ready));
        await harness.Fixture.Send(new SetDocumentReadersCommand(harness.Fixture.FamilyId, harness.Fixture.ManagerId,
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

        await harness.ReceiveAsync("@fixture_bot guarda y permite buscar para la familia: MENÚ SINTÉTICO", 61);
        await harness.ProcessAsync();
        Guid document;
        await using (var pendingDb = harness.Fixture.Open())
        {
            document = (await pendingDb.Set<TelegramDocumentImportRecord>().SingleAsync()).DocumentId!.Value;
        }

        await harness.Fixture.Send(new RevokeDocumentTelegramSearchCommand(harness.Fixture.FamilyId,
            harness.Fixture.ManagerId, document));
        var observations = yaker.Observations;
        yaker.Ready = true;
        await harness.ProcessAsync();

        await using var db = harness.Fixture.Open();
        Assert.Equal("stale", (await db.Set<TelegramDocumentImportRecord>().SingleAsync()).IndexState);
        Assert.Equal("pending", (await db.Set<DocumentContentIndex>().SingleAsync()).State);
        Assert.Equal(observations, yaker.Observations);
        Assert.Equal(1, yaker.Publications);
        Assert.Single(harness.Fixture.Messages.Sent);
    }

    [System.Runtime.Versioning.SupportedOSPlatform("linux")]
    private static Task<ImportHarness> CreatePendingHarnessAsync(IYakerClient index)
    {
        var config = new ConfigurationBuilder().AddInMemoryCollection(
            new Dictionary<string, string?> { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        return ImportHarness.CreateAsync(MenuPdf(), config, services =>
        {
            services.AddSingleton(index);
            services.AddScoped<TelegramGroupDocumentAnswers>();
            services.AddScoped<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        });
    }

    private sealed class PendingYaker : IYakerClient
    {
        private YakerOperation? _operation;
        public bool Ready { get; set; }
        public int Publications { get; private set; }
        public int Observations { get; private set; }

        public Task<YakerOperation> PublishAsync(string sourceKey, YakerPublication publication, CancellationToken cancellationToken = default)
        {
            Publications++;
            _operation = new(Guid.NewGuid(), sourceKey, publication.Revision, "pending", null, null);
            return Task.FromResult(_operation);
        }

        public Task<YakerOperation> GetOperationAsync(Guid operationId, CancellationToken cancellationToken = default)
        {
            Observations++;
            Assert.NotNull(_operation);
            Assert.Equal(_operation.Id, operationId);
            return Task.FromResult(Ready ? _operation with { State = "ready", ActiveRevision = _operation.Revision } : _operation);
        }

        public Task<IReadOnlyList<YakerPassage>> SearchRestrictedAsync(string query, YakerSearchMode mode, int limit,
            IReadOnlyList<YakerSourceRevision> sourceRevisions, CancellationToken cancellationToken = default)
        {
            if (sourceRevisions.Count == 0) return Task.FromResult<IReadOnlyList<YakerPassage>>([]);
            Assert.True(Ready);
            Assert.NotNull(_operation);
            var pair = Assert.Single(sourceRevisions);
            Assert.Equal(_operation.SourceKey, pair.SourceKey);
            Assert.Equal(_operation.Revision, pair.Revision);
            return Task.FromResult<IReadOnlyList<YakerPassage>>(
                [new("Lunes: lentejas, arroz y pera.", pair.SourceKey, pair.Revision, null, 1, 1)]);
        }

        public Task<IReadOnlyList<YakerPassage>> SearchAsync(string query, YakerSearchMode mode, int limit,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();

        public Task WithdrawAsync(string sourceKey, string expectedRevision, CancellationToken cancellationToken = default) =>
            throw new NotSupportedException();

        public Task<bool> RetireExactRevisionAsync(string sourceKey, string expectedRevision,
            CancellationToken cancellationToken = default) => throw new NotSupportedException();
    }
}
