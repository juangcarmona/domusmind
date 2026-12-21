using System.Text.Json;
using System.Threading.Channels;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging.Abstractions;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramAgendaReceiverQualificationTests
{
    [TelegramPostgreSqlFact]
    public Task VerifiedAudienceReceivesOneDeterministicOccurrence() =>
        QualifyAsync((_, _) => Task.CompletedTask, "Confirmed", 1);

    [TelegramPostgreSqlFact]
    public Task ReceiverMembershipUpdateStopsAnAlreadyProducedAgenda() =>
        QualifyAsync(async (_, updates) =>
        {
            await updates.EnqueueAndWaitAsync(JsonSerializer.SerializeToElement(new
            {
                update_id = 103,
                chat_member = new { chat = new { id = TelegramDatabaseFixture.ChatId } },
            }), 104);
        }, "Cancelled", 0);

    [TelegramPostgreSqlFact]
    public Task RevokedGrantStopsAnAlreadyProducedAgenda() =>
        QualifyAsync(async (fixture, _) =>
        {
            await fixture.Send(new RevokeTelegramReadGrantCommand(fixture.FamilyId, fixture.ManagerId));
        }, "Cancelled", 0);

    [TelegramPostgreSqlFact]
    public Task UncertainSendKeepsTheOccurrenceFenceWithoutRetrying() =>
        QualifyAsync((fixture, _) =>
        {
            fixture.Messages.Result = new("Uncertain", "transport_unknown");
            return Task.CompletedTask;
        }, "Uncertain", 1);

    [TelegramPostgreSqlFact]
    public Task OperatorPauseThenReceiverRestartKeepsTheOccurrenceFenced() =>
        QualifyAsync(async (fixture, _) =>
        {
            await using var db = fixture.Open();
            var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
            var paused = await fixture.Send(new PauseTelegramPublicationCommand(
                fixture.FamilyId, fixture.ManagerId, job.Id, job.Revision));
            Assert.Equal("Paused", paused.State);
        }, "Cancelled", 0, verifyRestart: true);

    private static async Task QualifyAsync(Func<TelegramDatabaseFixture, ControlledPolling, Task> beforeDelivery,
        string expectedState, int expectedSends, bool verifyRestart = false)
    {
        var updates = new ControlledPolling();
        await using var fixture = await TelegramDatabaseFixture.CreateAsync(updates);
        fixture.Clock.Now = DateTimeOffset.Parse("2026-12-14T07:59:50Z");
        fixture.Bot.Count = 3;
        await fixture.Pair();

        using var receiver = new TelegramIngressWorker(fixture.Services.GetRequiredService<IServiceScopeFactory>(),
            fixture.Clock, fixture.Process, NullLogger<TelegramIngressWorker>.Instance);
        await receiver.StartAsync(default);
        try
        {
            await updates.EstablishContinuityAsync();
            var manager = await BindAsync(fixture, updates, fixture.ManagerId, TelegramDatabaseFixture.HumanId, 100);
            var participant = await BindAsync(fixture, updates, fixture.MemberId, TelegramDatabaseFixture.HumanId + 1, 101);
            var incomplete = await fixture.Send(new AttestTelegramAudienceCommand(fixture.FamilyId, fixture.ManagerId, [manager]));
            Assert.Equal("audience_changed", incomplete.Reason);
            var attested = await fixture.Send(new AttestTelegramAudienceCommand(fixture.FamilyId, fixture.ManagerId, [manager, participant]));
            Assert.Equal("Verified", attested.State);

            await using var db = fixture.Open();
            var stream = await db.Set<TelegramStreamRecord>().AsNoTracking().SingleAsync();
            Assert.Equal(102, stream.NextOffset);
            var agenda = new TelegramAnswerHarness(fixture, stream);
            await agenda.SeedSources();

            var settings = await fixture.Query(new GetTelegramReadSettingsQuery(fixture.FamilyId, fixture.ManagerId));
            var grant = await fixture.Send(new CreateTelegramReadGrantCommand(fixture.FamilyId, fixture.ManagerId,
                new(["Agenda"], true, [], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true)));
            var job = await fixture.Send(new CreateTelegramPublicationCommand(fixture.FamilyId, fixture.ManagerId,
                new("Agenda familiar", grant.Id, true, [], "Europe/Madrid", "09:00", "22:00", "08:00")));
            await fixture.Send(new EnableTelegramPublicationCommand(fixture.FamilyId, fixture.ManagerId, job.Id,
                new(1, settings.Disclosures.Revision, true)));

            fixture.Clock.Now = fixture.Clock.Now.AddSeconds(10);
            var candidates = await Task.WhenAll(ScheduleAsync(fixture, job.Id), ScheduleAsync(fixture, job.Id));
            var execution = Assert.Single(candidates, x => x.HasValue)!.Value;
            Assert.True(await agenda.Produce(execution));
            await beforeDelivery(fixture, updates);
            await agenda.Deliver(execution);
            await agenda.Deliver(execution);

            Assert.Null(await ScheduleAsync(fixture, job.Id));
            Assert.Equal(expectedSends, fixture.Messages.Sent.Count);
            foreach (var sent in fixture.Messages.Sent)
            {
                Assert.Equal(TelegramDatabaseFixture.ChatId, sent.ChatId);
                Assert.Null(sent.Reply);
                Assert.Contains("Cita compartida", sent.Text);
                Assert.DoesNotContain("SENTINEL", sent.Text);
            }

            var recorded = await db.Set<TelegramExecutionRecord>().SingleAsync();
            Assert.Equal(expectedState, recorded.State);
            Assert.Null(recorded.ResultCiphertext);
            Assert.Equal(new DateOnly(2026, 12, 14), (await db.Set<TelegramPublicationJobRecord>().SingleAsync()).LocalDateFence);
            Assert.Equal(0, fixture.Assistant.Calls);
            if (verifyRestart)
                await VerifyRestartAsync(fixture, receiver, updates, stream, job.Id, execution);
        }
        finally
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await receiver.StopAsync(timeout.Token);
        }
    }

    private static async Task VerifyRestartAsync(TelegramDatabaseFixture fixture, TelegramIngressWorker receiver,
        ControlledPolling updates, TelegramStreamRecord previousStream, Guid jobId, Guid executionId)
    {
        using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
        await receiver.StopAsync(timeout.Token);
        fixture.Clock.Now = fixture.Clock.Now.AddSeconds(61);
        using var replacement = new TelegramIngressWorker(fixture.Services.GetRequiredService<IServiceScopeFactory>(),
            fixture.Clock, new TelegramProcessIdentity(), NullLogger<TelegramIngressWorker>.Instance);
        await replacement.StartAsync(timeout.Token);
        try
        {
            await updates.EstablishContinuityAsync();
            await using var db = fixture.Open();
            var stream = await db.Set<TelegramStreamRecord>().SingleAsync();
            Assert.True(stream.Epoch > previousStream.Epoch);
            Assert.Equal("Paused", (await db.Set<TelegramPairingRecord>().SingleAsync()).State);
            var job = await db.Set<TelegramPublicationJobRecord>().SingleAsync();
            Assert.Equal("Paused", job.State);
            Assert.Equal(new DateOnly(2026, 12, 14), job.LocalDateFence);
            Assert.Null(await ScheduleAsync(fixture, jobId));
            var execution = await db.Set<TelegramExecutionRecord>().SingleAsync();
            Assert.Equal(executionId, execution.Id);
            Assert.Equal("Cancelled", execution.State);
            Assert.Empty(fixture.Messages.Sent);
        }
        finally
        {
            using var stopTimeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await replacement.StopAsync(stopTimeout.Token);
        }
    }

    private static async Task<Guid> BindAsync(TelegramDatabaseFixture fixture, ControlledPolling updates,
        Guid accountId, long sender, long updateId)
    {
        var proof = await fixture.Send(new BeginTelegramIdentityCommand(fixture.FamilyId, accountId));
        var incoming = TelegramIngressPrivacyTests.Update(proof.Instruction, updateId: updateId,
            sender: sender, sent: fixture.Clock.Now.UtcDateTime);
        await updates.EnqueueAndWaitAsync(incoming, updateId + 1);
        return (await fixture.Send(new ConfirmTelegramIdentityCommand(fixture.FamilyId, accountId, proof.ChallengeId))).Id;
    }

    private static async Task<Guid?> ScheduleAsync(TelegramDatabaseFixture fixture, Guid jobId)
    {
        await using var scope = fixture.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramPublicationScheduler>().ScheduleAsync(jobId, default);
    }

    private sealed class ControlledPolling : ITelegramUpdates
    {
        private readonly Channel<JsonElement[]> _incoming = Channel.CreateUnbounded<JsonElement[]>();
        private readonly Channel<long> _offsets = Channel.CreateUnbounded<long>();

        public Task<bool> HasWebhookAsync(CancellationToken ct) => Task.FromResult(false);

        public async Task<JsonElement[]> PollAsync(long offset, CancellationToken ct)
        {
            await _offsets.Writer.WriteAsync(offset, ct);
            return await _incoming.Reader.ReadAsync(ct);
        }

        public async Task EstablishContinuityAsync()
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            Assert.Equal(0, await _offsets.Reader.ReadAsync(timeout.Token));
            await _incoming.Writer.WriteAsync([], timeout.Token);
            Assert.Equal(0, await _offsets.Reader.ReadAsync(timeout.Token));
        }

        public async Task EnqueueAndWaitAsync(JsonElement update, long expectedOffset)
        {
            using var timeout = new CancellationTokenSource(TimeSpan.FromSeconds(10));
            await _incoming.Writer.WriteAsync([update], timeout.Token);
            while (await _offsets.Reader.ReadAsync(timeout.Token) < expectedOffset) { }
        }
    }
}
