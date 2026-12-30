using DomusMind.Infrastructure.Tests.Documents;
using DomusMind.Modules.Documents;
using DomusMind.Modules.Documents.Contracts;
using DomusMind.Application.Abstractions.Integrations.Knowledge;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Documents;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Documents;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramDocumentImportPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task SharedMenuConsentSurvivesRevalidatedReceiverRestartAndLaterRevocationStillWins()
    {
        if (!OperatingSystem.IsLinux()) return;
        IServiceCollection registrations = null!;
        var yaker = new PendingYaker { Ready = true };
        var model = new TelegramFixtureConversation();
        var configuration = new ConfigurationBuilder().AddInMemoryCollection(new Dictionary<string, string?>
            { ["Telegram:DocumentGroupSearchEnabled"] = "true" }).Build();
        await using var harness = await ImportHarness.CreateAsync(MenuPdf(), configuration, services =>
        {
            registrations = services;
            model.Register(services);
            services.AddSingleton<IYakerClient>(yaker);
            services.AddScoped<TelegramGroupDocumentAnswers>();
            services.AddSingleton<IDocumentTextExtractor, PdfDocumentTextExtractor>();
            services.AddScoped<IDocumentIndexWriteLock, DocumentIndexWriteLock>();
        }, approveFamilyKnowledge: true);
        var fixture = harness.Fixture;
        IServiceProvider currentProvider = fixture.Services;
        await EnableDocumentToolAsync(harness, model, provider: () => currentProvider);
        await harness.ReceiveAsync("@fixture_bot /save_search Menú antes del reinicio", 300);
        await harness.ProcessAsync();
        HouseholdDocument original;
        TelegramPairingRecord before;
        await using (var db = fixture.Open())
        {
            original = await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync();
            before = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
            Assert.Equal("ready", (await db.Docs().Set<DocumentContentIndex>().SingleAsync()).State);
            Assert.True(original.TelegramGroupSearchAllowed);
            Assert.Equal(before.Generation, original.TelegramPairingGeneration);
        }
        var originalQuestion = await harness.Answers.Mention("@fixture_bot ¿Qué comen el lunes en el menú?", 301);
        Assert.True(await harness.Answers.Produce(originalQuestion));
        await harness.Answers.Deliver(originalQuestion);
        AssertMenuCitation(fixture.Messages.Sent.Last().Text, original.Id.Value);

        // A different DI process identity and real persisted stream evidence replace the old producer.
        fixture.Clock.Now = fixture.Clock.Now.AddSeconds(61);
        var replacement = new TelegramProcessIdentity();
        registrations.AddSingleton(replacement);
        registrations.AddSingleton(Options.Create(new TelegramOptions { RecoverVerifiedAudienceAfterRestart = true }));
        registrations.AddScoped<ITelegramStreamEvidence>(sp => sp.GetRequiredService<TelegramStreamStore>());
        await using var services = registrations.BuildServiceProvider();
        currentProvider = services;
        long epoch;
        await using (var scope = services.CreateAsyncScope())
        {
            var store = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
            var lease = Assert.IsType<TelegramStreamRecord>(await store.AcquireAsync(TelegramDatabaseFixture.BotId,
                replacement.Id, default));
            epoch = lease.Epoch;
            Assert.True(epoch > before.EvidenceEpoch);
            var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
            Assert.Equal("RecoveryPending", (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).State);
            await TelegramExecutionRetention.RecoverAsync(db, scope.ServiceProvider.GetRequiredService<ITelegramTransientBodies>(),
                TelegramDatabaseFixture.BotId, epoch, default);
            await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(
                new(TelegramDatabaseFixture.BotId, "fixture_bot"), replacement.Id, epoch, [], default);
            await scope.ServiceProvider.GetRequiredService<TelegramReceiverRecovery>()
                .RevalidateAsync(TelegramDatabaseFixture.BotId, replacement.Id, epoch, default);
            db.ChangeTracker.Clear();
            var after = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
            Assert.Equal("Verified", after.State);
            Assert.Equal(before.Generation, after.Generation);
            Assert.Equal(before.AttestedAtUtc, after.AttestedAtUtc);
            Assert.Equal(epoch, after.EvidenceEpoch);
            var kept = await db.Docs().Set<HouseholdDocument>().AsNoTracking().SingleAsync();
            Assert.Equal(original.TelegramPairingGeneration, kept.TelegramPairingGeneration);
            Assert.Equal(original.TelegramShareFileRevisionId, kept.TelegramShareFileRevisionId);
            Assert.Equal(original.Version, kept.Version);
        }

        var question = await RestartQuestion(services, fixture, replacement.Id, epoch, 302);
        await RestartDeliver(services, question);
        AssertMenuCitation(fixture.Messages.Sent.Last().Text, original.Id.Value);
        Assert.Equal(1, yaker.Publications);
        Assert.Equal(0, fixture.Assistant.Calls);

        var withheld = await RestartQuestion(services, fixture, replacement.Id, epoch, 303);
        await fixture.Send(new SetDocumentReaders.Command(fixture.FamilyId, fixture.ManagerId,
            original.Id.Value, original.Version, []));
        var count = fixture.Messages.Sent.Count;
        await RestartDeliver(services, withheld);
        Assert.Equal(count, fixture.Messages.Sent.Count);
        var denied = await Assert.ThrowsAsync<DocumentException>(() => fixture.Query(new DownloadDocument.Query(
            fixture.FamilyId, fixture.MemberId, original.Id.Value)));
        Assert.Equal(404, denied.Status);
        await using var verify = fixture.Open();
        Assert.Equal("Cancelled", (await verify.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == withheld)).State);

        var afterRevocation = await RestartQuestion(services, fixture, replacement.Id, epoch, 304);
        await RestartDeliver(services, afterRevocation);
        var refusal = fixture.Messages.Sent.Last().Text;
        Assert.Contains("Shared document results", refusal);
        Assert.DoesNotContain("lentejas", refusal, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain($"/documents/{original.Id.Value:D}", refusal);
    }

    private static void AssertMenuCitation(string text, Guid id)
    {
        Assert.Contains("Shared document results", text);
        Assert.Contains("lentejas", text, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("pág. 1 · versión 1", text);
        Assert.Contains($"/documents/{id:D}?revision=1&page=1", text);
    }

    private static async Task<Guid> RestartQuestion(ServiceProvider provider, TelegramDatabaseFixture fixture,
        Guid owner, long epoch, long updateId)
    {
        await using var scope = provider.CreateAsyncScope();
        var bot = new TelegramBotIdentity(TelegramDatabaseFixture.BotId, "fixture_bot");
        var raw = TelegramIngressPrivacyTests.Update("@fixture_bot ¿Qué comen el lunes en el menú?",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: updateId,
            sent: fixture.Clock.Now.UtcDateTime);
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(bot, owner, epoch,
            TelegramMentionFilter.Normalize([raw], bot), default);
        var db = scope.ServiceProvider.GetRequiredService<DomusMindDbContext>();
        var execution = await db.Set<TelegramExecutionRecord>().AsNoTracking().SingleAsync(x => x.UpdateId == updateId);
        Assert.Equal(epoch, execution.StreamEpoch);
        Assert.True(await scope.ServiceProvider.GetRequiredService<TelegramAnswerExecution>().ProduceAsync(execution.Id, default));
        return execution.Id;
    }

    private static async Task RestartDeliver(ServiceProvider provider, Guid id)
    {
        await using var scope = provider.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<TelegramResultDelivery>().DeliverAsync(id, default);
    }
}
