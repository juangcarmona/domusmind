using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReadGrantPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task ADecisionAfterAWithdrawalIsANewGrantAndOnlyOneIsCurrent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        await using var db = f.Open(); var first = await db.Set<TelegramReadGrantRecord>().AsNoTracking().SingleAsync();
        await Decide(f, false); await Decide(f, true);
        var grants = await db.Set<TelegramReadGrantRecord>().AsNoTracking().ToListAsync();
        Assert.Equal(2, grants.Count); Assert.NotNull(grants.Single(x => x.Id == first.Id).RevokedAtUtc);
        Assert.NotEqual(first.Id, Assert.Single(grants, x => x.RevokedAtUtc == null).Id);
    }

    [TelegramPostgreSqlFact]
    public async Task A_change_of_the_model_in_use_rejects_admission_until_new_consent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        var provider = Assert.Single((await State(f)).Models);
        Assert.Equal(("synthetic-model", "Local"), (provider.Model, provider.Hosting));
        Assert.True((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
        f.Models.Models = [f.Models.Models[0] with { Model = "another-model" }];
        var changed = await State(f);
        Assert.False((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).ConsentCurrent);
        Assert.False(changed.Allowed); Assert.Equal("consent_review_required", changed.Reason);
        await h.Process([TelegramIngressPrivacyTests.Update("@fixture_bot agenda de hoy",
            new[] { new { type = "mention", offset = 0, length = 12 } }, sent: f.Clock.Now.UtcDateTime)]);
        await using var db = f.Open(); Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task GrantAndItsAuditExpireNinetyDaysAfterTheWithdrawal()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        await Decide(f, false);
        await using var db = f.Open();
        f.Clock.Now = f.Clock.Now.AddDays(89);
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<ITelegramTransientBodies>(), f.Clock.Now.UtcDateTime, default);
        var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync(); Assert.NotNull(grant.RevokedAtUtc);
        Assert.True(await db.Set<TelegramSecurityAuditRecord>().AnyAsync(x => x.GrantId == grant.Id));
        f.Clock.Now = f.Clock.Now.AddDays(1);
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<ITelegramTransientBodies>(), f.Clock.Now.UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramReadGrantRecord>().ToListAsync());
        Assert.False(await db.Set<TelegramSecurityAuditRecord>().AnyAsync(x => x.GrantId == grant.Id));
        Assert.NotEmpty(await db.Set<TelegramStreamRecord>().ToListAsync());
    }

    private static Task<TelegramAssistance> State(TelegramDatabaseFixture f) => f.Query(new TelegramGroupAssistance.Query(f.FamilyId, f.ManagerId));

    private static async Task Decide(TelegramDatabaseFixture f, bool allow)
    {
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        await f.Send(new TelegramGroupAssistance.Command(f.FamilyId, f.ManagerId, new(pairing.Id, pairing.Generation, (await f.DisclosureAsync()).Revision, allow)));
    }
}
