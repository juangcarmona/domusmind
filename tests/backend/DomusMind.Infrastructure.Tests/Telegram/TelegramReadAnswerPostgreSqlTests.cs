using DomusMind.Application.Abstractions.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Assistant;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Lists;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReadAnswerPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task FourPositiveSpanishDirectReadsUseOnlySharedSourcesAndEraseBodiesAfterSameGroupDelivery()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var cases = new[] { ("😀 consulta @fixture_bot agenda de hoy", "Cita compartida"),
            ("@fixture_bot tareas pendientes de hoy", "Tarea compartida"),
            ("@fixture_bot qué hay en las listas", "Pan compartido"),
            ("@fixture_bot quién es responsable de las áreas", "Área compartida") };
        long update = 100;
        foreach (var (question, expected) in cases)
        {
            f.Sql.Readers.Clear(); var id = await h.Mention(question, update++);
            Assert.True(await h.Produce(id));
            await using (var producedDb = f.Open())
            {
                var produced = await producedDb.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == id);
                Assert.Equal("Produced", produced.State); Assert.Null(produced.InputCiphertext); Assert.NotNull(produced.ResultCiphertext);
            }
            await h.Deliver(id);
            var text = string.Join("\n", f.Messages.Sent.Select(x => x.Text));
            Assert.Contains(expected, text); Assert.Contains("Manager · DomusMind · consulta directa", text);
            Assert.DoesNotContain("PRIVATE-", text); Assert.DoesNotContain("UNKNOWN-", text);
            Assert.DoesNotContain("OWNER-ONLY-", text); Assert.DoesNotContain("CROSS-HOUSEHOLD-", text);
            Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("external_calendar_entries", sql, StringComparison.OrdinalIgnoreCase));
            Assert.All(f.Sql.Readers, sql => Assert.DoesNotContain("chat_messages", sql, StringComparison.OrdinalIgnoreCase));
            await using var db = f.Open(); var row = await db.Set<TelegramExecutionRecord>().SingleAsync(x => x.Id == id);
            Assert.Equal("Confirmed", row.State); Assert.Null(row.InputCiphertext); Assert.Null(row.ResultCiphertext);
            Assert.All(await db.Set<TelegramDeliveryPartRecord>().Where(x => x.ExecutionId == id).ToListAsync(), x => Assert.Equal("Confirmed", x.State));
            Assert.Empty(await db.ChatMessages.ToListAsync()); Assert.Empty(await db.InboxItems.ToListAsync()); Assert.Empty(await db.EventLog.ToListAsync());
        }
        Assert.Equal(0, f.Assistant.Calls);
        Assert.All(f.Messages.Sent, x => { Assert.Equal(TelegramDatabaseFixture.ChatId, x.ChatId); Assert.Equal(20, x.Reply); });
    }

    [TelegramPostgreSqlFact]
    public async Task InferenceHasEmptyHistoryMinimalSharedContextEffectiveFallbackAndNoWriteTools()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        f.Routes.Targets = [f.Routes.Targets[0], new(Guid.NewGuid(), "Synthetic fallback", "Local", "Ollama", "http://loopback.fixture.invalid", "fallback-model", null)];
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda", "Tasks", "Lists", "Areas"], true, [], "Europe/Madrid", 1, true, settings.Disclosures.Revision, true)));
        f.Assistant.Fallback = true;
        var id = await h.Mention("@fixture_bot compara las listas de la familia");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Equal(1, f.Assistant.Calls); var request = f.Assistant.Last!;
        Assert.Empty(request.Conversation); Assert.False(request.CanStageProposal); Assert.NotNull(request.ExpectedRouteFingerprint);
        Assert.Contains("Pan compartido", request.AuthorizedContext);
        Assert.DoesNotContain("PRIVATE-", request.AuthorizedContext); Assert.DoesNotContain("UNKNOWN-", request.AuthorizedContext);
        Assert.DoesNotContain("OWNER-ONLY-", request.AuthorizedContext); Assert.DoesNotContain("CROSS-HOUSEHOLD-", request.AuthorizedContext);
        Assert.DoesNotContain("private@fixture", request.AuthorizedContext); Assert.DoesNotContain("ResourceId", request.AuthorizedContext);
        var text = string.Join("\n", f.Messages.Sent.Select(x => x.Text));
        Assert.Contains("Synthetic fallback", text); Assert.Contains("fallback-model", text); Assert.Contains("proveedor alternativo", text);
    }

    [TelegramPostgreSqlFact]
    public async Task ActionsUseOnlyFixedAuthenticatedCaptureLinkWithoutCopyingStagingOrChangingRecords()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        var id = await h.Mention("@fixture_bot añade SECRET-REQUEST-CONTENT a la lista");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Equal(0, f.Assistant.Calls);
        var text = Assert.Single(f.Messages.Sent).Text;
        Assert.Contains("http://node-home.fixture.invalid/inbox", text); Assert.DoesNotContain("SECRET-REQUEST-CONTENT", text);
        Assert.DoesNotContain("?", text); Assert.DoesNotContain("token", text, StringComparison.OrdinalIgnoreCase);
        await using var db = f.Open(); Assert.Empty(await db.InboxItems.ToListAsync()); Assert.Empty(await db.EventLog.ToListAsync());
        Assert.Equal(1, await db.Tasks.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task ModelProposalCannotStageOrExecuteAndUnavailableProviderIsHonest()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, true);
        f.Assistant.Proposal = new("CreatePlan", null, null, "UNAUTHORIZED-MODEL-WRITE", null, null, null, null, null, null, null, null);
        var first = await h.Mention("@fixture_bot compara la agenda de hoy");
        Assert.True(await h.Produce(first)); await h.Deliver(first);
        Assert.Contains("/inbox", Assert.Single(f.Messages.Sent).Text); Assert.DoesNotContain("UNAUTHORIZED-MODEL-WRITE", f.Messages.Sent[0].Text);
        f.Assistant.Unavailable = true; var second = await h.Mention("@fixture_bot recomienda prioridades para las tareas", 101);
        Assert.True(await h.Produce(second)); await h.Deliver(second);
        var text = f.Messages.Sent[^1].Text; Assert.Contains("no está disponible", text);
        Assert.DoesNotContain("fixture error", text); Assert.DoesNotContain("provider.fixture", text);
        await using var db = f.Open(); Assert.Empty(await db.InboxItems.ToListAsync()); Assert.Equal(2, await db.CalendarEvents.CountAsync());
    }

    [TelegramPostgreSqlFact]
    public async Task CapabilityResourceAndVisibilityLimitsCannotExpandThroughTheQuestion()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f, false, ["Areas"]);
        var id = await h.Mention("@fixture_bot listas compartidas");
        Assert.True(await h.Produce(id)); await h.Deliver(id);
        Assert.Contains("no está autorizada", Assert.Single(f.Messages.Sent).Text);
        Assert.DoesNotContain("Pan compartido", f.Messages.Sent[0].Text); Assert.Equal(0, f.Assistant.Calls);
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Lists"], false, [h.PrivateListId], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true))));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Lists"], false, [h.SharedListId], "Europe/Madrid", 1, false, settings.Disclosures.Revision, true)));
        var second = await h.Mention("@fixture_bot listas compartidas", 101);
        Assert.True(await h.Produce(second)); await h.Deliver(second);
        Assert.Contains("Pan compartido", f.Messages.Sent[^1].Text); Assert.DoesNotContain("PRIVATE-", f.Messages.Sent[^1].Text);
    }

    [TelegramPostgreSqlFact]
    public async Task RemoteIdentityChecksRunBeforeFencedProofTransaction()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await f.Pair();
        await using var scope = f.Services.CreateAsyncScope();
        var db = scope.ServiceProvider.GetRequiredService<DomusMind.Infrastructure.Persistence.DomusMindDbContext>();
        var lease = (await scope.ServiceProvider.GetRequiredService<TelegramStreamStore>().AcquireAsync(TelegramDatabaseFixture.BotId, f.Process.Id, default))!;
        var challenge = await f.Send(new BeginTelegramIdentityCommand(f.FamilyId, f.ManagerId));
        f.Bot.BeforeCall = () => Assert.Null(db.Database.CurrentTransaction);
        await scope.ServiceProvider.GetRequiredService<TelegramUpdateProcessor>().ProcessAsync(new(TelegramDatabaseFixture.BotId, "fixture_bot"),
            lease.OwnerId, lease.Epoch, TelegramMentionFilter.Normalize([TelegramIngressPrivacyTests.Update(challenge.Instruction, sent: f.Clock.Now.UtcDateTime)],
                new(TelegramDatabaseFixture.BotId, "fixture_bot")), default);
        f.Bot.BeforeCall = null;
        Assert.NotNull((await db.Set<TelegramBindingChallengeRecord>().SingleAsync()).ObservedAtUtc);
        Assert.Equal(101, (await db.Set<TelegramStreamRecord>().SingleAsync()).NextOffset);
    }
}
