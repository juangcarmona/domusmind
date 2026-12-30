using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramAnswerReliabilityTests
{
    [TelegramPostgreSqlFact]
    public async Task CompetingProductionAndDeliveryClaimsCannotRepeatInferenceOrTransport()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot compara las tareas pendientes");
        var claims = await Task.WhenAll(h.Produce(id), h.Produce(id));
        Assert.Single(claims, x => x); Assert.Equal(1, model.Calls);
        await Task.WhenAll(h.Deliver(id), h.Deliver(id));
        Assert.Single(f.Messages.Sent);
        Assert.False(await h.Produce(id)); await h.Deliver(id); Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationDuringInferenceDiscardsResultWithoutSendingOrReenteringProduction()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot compara las tareas pendientes");
        model.Script = async (_, _) =>
        {
            await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
            return new("Synthetic result after revocation.", []);
        };
        Assert.False(await h.Produce(id)); await h.Deliver(id);
        Assert.Empty(f.Messages.Sent); Assert.Equal(1, model.Calls); Assert.False(await h.Produce(id));
        await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync();
        Assert.Equal("Cancelled", row.State); Assert.Null(row.InputCiphertext); Assert.Null(row.ResultCiphertext);
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationAfterPartClaimAndBeforeNetworkPreventsSendAndClosesAsKnownUnsent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var id = await h.Mention("/today@fixture_bot"); Assert.True(await h.Produce(id));
        var revoked = false;
        f.Bot.DuringCount = async () =>
        {
            await using var probe = f.Open();
            if (!revoked && await probe.Set<TelegramExecutionRecord>().AnyAsync(x => x.State == "Sending"))
            { revoked = true; await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId)); }
        };
        await h.Deliver(id); Assert.True(revoked); Assert.Empty(f.Messages.Sent);
        await using var db = f.Open(); Assert.Equal("Cancelled", (await db.Set<TelegramExecutionRecord>().SingleAsync()).State);
        Assert.All(await db.Set<TelegramDeliveryPartRecord>().ToListAsync(), x => Assert.Equal("Cancelled", x.State));
    }

    [TelegramPostgreSqlFact]
    public async Task AmbiguousSendStopsWithoutResendAndDefinitelyRejectedInteractiveHasNoRetryBudget()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        f.Messages.Result = new("Uncertain", "transport_acceptance_unknown");
        var first = await h.Mention("/today@fixture_bot"); Assert.True(await h.Produce(first));
        await h.Deliver(first); await h.Deliver(first); Assert.False(await h.Produce(first)); Assert.Single(f.Messages.Sent);
        await using (var db = f.Open())
        {
            var row = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == first);
            Assert.Equal("Uncertain", row.State); Assert.Null(row.ResultCiphertext);
        }
        f.Messages.Result = new("Rejected", "rate_limited", Retryable: true, RetryAfterSeconds: 1);
        var second = await h.Mention("@fixture_bot áreas compartidas", 101); Assert.True(await h.Produce(second));
        await h.Deliver(second); await h.Deliver(second); Assert.Equal(2, f.Messages.Sent.Count);
        await using var ended = f.Open(); var failed = await ended.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == second);
        Assert.Equal("Failed", failed.State); Assert.Null(failed.ResultCiphertext);
        Assert.Equal(1, (await ended.Set<TelegramDeliveryPartRecord>().SingleAsync(x => x.ExecutionId == second)).AttemptCount);
    }

    [TelegramPostgreSqlFact]
    public async Task InterruptedClaimBecomesUncertainAfterNewPollingEpochAndNeverReplaysTheProducer()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot compara las tareas pendientes"); Assert.True(await h.Produce(id));
        f.Messages.Crash = true; await Assert.ThrowsAsync<InvalidOperationException>(() => h.Deliver(id));
        Assert.Equal(1, model.Calls); Assert.Single(f.Messages.Sent);
        f.Clock.Now = f.Clock.Now.AddSeconds(61);
        await using var scope = f.Services.CreateAsyncScope();
        var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>()
            .AcquireAsync(TelegramDatabaseFixture.BotId, Guid.NewGuid(), default))!;
        await using var db = f.Open();
        await TelegramExecutionRetention.RecoverAsync(db, f.Services.GetRequiredService<ITelegramTransientBodies>(),
            TelegramDatabaseFixture.BotId, lease.Epoch, default);
        Assert.Equal("Uncertain", (await db.Set<TelegramExecutionRecord>().SingleAsync()).State);
        Assert.Equal("Uncertain", (await db.Set<TelegramDeliveryPartRecord>().SingleAsync()).State);
        Assert.False(await h.Produce(id)); await h.Deliver(id);
        Assert.Equal(1, model.Calls); Assert.Single(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task RevocationBetweenUnicodePartsPreservesAcknowledgedPrefixAndCancelsTheRest()
    {
        var model = new TelegramFixtureConversation
        {
            Script = (_, _) => Task.FromResult<TelegramPlanningReply?>(new(string.Concat(Enumerable.Repeat("👨‍👩‍👧‍👦a", 480)), [])),
        };
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot Synthetic request"); Assert.True(await h.Produce(id));
        await using (var ready = f.Open()) Assert.True(await ready.Set<TelegramDeliveryPartRecord>().CountAsync() > 1);
        f.Messages.DuringSend = async () => { await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId)); };
        await h.Deliver(id); Assert.Single(f.Messages.Sent);
        await using var db = f.Open(); var parts = await db.Set<TelegramDeliveryPartRecord>().OrderBy(x => x.Index).ToListAsync();
        Assert.Equal("Confirmed", parts[0].State); Assert.All(parts.Skip(1), x => Assert.Equal("Cancelled", x.State));
        var row = await db.Set<TelegramExecutionRecord>().SingleAsync(); Assert.Equal("Skipped", row.State); Assert.Equal("partial_policy", row.Reason); Assert.Null(row.ResultCiphertext);
    }

    [TelegramPostgreSqlFact]
    public async Task Model_text_cannot_apply_a_change_without_a_tool_and_confirmation()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        model.Script = (_, _) => Task.FromResult<TelegramPlanningReply?>(new("I created a plan.", []));
        var id = await h.Mention("@fixture_bot compara la agenda de hoy"); Assert.True(await h.Produce(id)); await h.Deliver(id);
        var text = Assert.Single(f.Messages.Sent).Text;
        Assert.Equal(1, model.Calls);
        Assert.DoesNotContain("/inbox", text);
        await using var db = f.Open();
        Assert.Equal(0, (await db.CalendarEvents.ToListAsync()).Count(plan => plan.Title.Value == "Synthetic created plan"));
        Assert.Empty(await db.EventLog.ToListAsync());
    }
}
