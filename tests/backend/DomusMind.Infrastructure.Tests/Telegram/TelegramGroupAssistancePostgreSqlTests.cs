using DomusMind.Agents.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>One decision of a manager lets the bot help in the group, and one decision ends it.</summary>
public sealed class TelegramGroupAssistancePostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task One_decision_replaces_the_temporary_permission_and_lets_the_assistant_read_what_the_household_shares()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        IReadOnlyList<string> tools = [];
        model.Script = async (input, ct) =>
        {
            await using var scope = f.Services.CreateAsyncScope();
            tools = await scope.ServiceProvider.GetRequiredService<Modules.Platform.Contracts.ITelegramConversationTools>().AllowedAsync(input.Scope, ct);
            return new("Synthetic answer", []);
        };

        await SetAsync(f, true);

        Assert.True((await StateAsync(f)).Allowed);
        Assert.Contains("Synthetic answer", await AskAsync(h, "@fixture_bot Synthetic question", 600));
        Assert.Superset(new HashSet<string>
        {
            ToolNames.ReadAgenda, TelegramToolNames.ReadTasks, TelegramToolNames.ReadAreas, TelegramToolNames.ReadSharedLists, TelegramToolNames.ReadAssets,
        }, tools.ToHashSet());
        await using var db = f.Open();
        var grant = Assert.Single(await db.Set<TelegramReadGrantRecord>().Where(item => item.RevokedAtUtc == null).ToListAsync());
        Assert.Null(grant.ExpiresAtUtc);
    }

    [TelegramPostgreSqlFact]
    public async Task Withdrawing_it_stops_the_answers_and_the_daily_summary()
    {
        var model = new TelegramFixtureConversation();
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: model.Register);
        var h = await StartAsync(f);
        await SetAsync(f, true);
        await PublishDailyAsync(f);

        await SetAsync(f, false);

        Assert.False((await StateAsync(f)).Allowed);
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).Publishing);
        await h.Process([TelegramIngressPrivacyTests.Update("@fixture_bot Synthetic question",
            new[] { new { type = "mention", offset = 0, length = 12 } }, updateId: 610, sent: f.Clock.Now.UtcDateTime)]);
        await using var db = f.Open();
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(item => item.UpdateId == 610));
        Assert.Equal(0, model.Calls);
    }

    [TelegramPostgreSqlFact]
    public async Task A_change_of_model_asks_for_a_new_decision_and_the_daily_summary_follows_it()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await StartAsync(f);
        await SetAsync(f, true);
        await PublishDailyAsync(f);

        f.Models.Models = [f.Models.Models[0] with { Model = "another-model" }];
        var state = await StateAsync(f);
        Assert.False(state.Allowed);
        Assert.Equal("consent_review_required", state.Reason);
        Assert.Equal("another-model", Assert.Single(state.Models).Model);

        await SetAsync(f, true);
        Assert.True((await StateAsync(f)).Allowed);
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).Publishing);
    }

    [TelegramPostgreSqlFact]
    public async Task Only_a_manager_decides_and_only_for_what_they_saw()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync();
        await StartAsync(f);
        var request = await RequestAsync(f, true);

        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(new TelegramGroupAssistance.Command(f.FamilyId, f.MemberId, request)));
        await RefusedAsync(request with { PairingGeneration = request.PairingGeneration + 1 }, "configuration_changed");
        await RefusedAsync(request with { DisclosureRevision = "earlier" }, "disclosures_changed");
        await RefusedAsync(request with { PairingId = Guid.NewGuid() }, "not_paired");
        Assert.False((await StateAsync(f)).Allowed);

        async Task RefusedAsync(SetTelegramAssistanceRequest refused, string code) => Assert.Equal(code,
            (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new TelegramGroupAssistance.Command(f.FamilyId, f.ManagerId, refused)))).Code);
    }

    private static async Task<TelegramAnswerHarness> StartAsync(TelegramDatabaseFixture f)
    {
        var harness = await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open();
        var household = await db.Families.SingleAsync(item => item.Id == FamilyId.From(f.FamilyId));
        household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, "Europe/Madrid");
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
        return harness;
    }

    private static Task<TelegramAssistance> StateAsync(TelegramDatabaseFixture f) =>
        f.Query(new TelegramGroupAssistance.Query(f.FamilyId, f.ManagerId));

    private static async Task<SetTelegramAssistanceRequest> RequestAsync(TelegramDatabaseFixture f, bool allow)
    {
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        return new(pairing.Id, pairing.Generation, (await StateAsync(f)).DisclosureRevision, allow);
    }

    private static async Task SetAsync(TelegramDatabaseFixture f, bool allow) =>
        await f.Send(new TelegramGroupAssistance.Command(f.FamilyId, f.ManagerId, await RequestAsync(f, allow)));

    private static async Task PublishDailyAsync(TelegramDatabaseFixture f)
    {
        var current = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var request = await RequestAsync(f, true);
        await f.Send(new SaveTelegramSharedAgendaCommand(f.FamilyId, f.ManagerId, new(request.PairingId, request.PairingGeneration,
            current.GrantRevision, current.JobRevision, request.DisclosureRevision, false, true, "09:00")));
    }

    private static async Task<string> AskAsync(TelegramAnswerHarness h, string text, long update)
    {
        var before = h.Fixture.Messages.Sent.Count;
        var id = await h.Mention(text, update);
        Assert.True(await h.Produce(id));
        await h.Deliver(id);
        return string.Join('\n', h.Fixture.Messages.Sent.Skip(before).Select(message => message.Text));
    }
}
