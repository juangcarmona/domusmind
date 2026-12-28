using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Infrastructure.BackgroundJobs.Telegram;
using DomusMind.Application.Abstractions.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class TelegramReadGrantPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task GrantRequiresCurrentManagerExplicitScopeDisclosureAcknowledgementAndBoundedExpiry()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var valid = new DomusMind.Contracts.Chats.Telegram.CreateTelegramReadGrantRequest(["Agenda"], true, [],
            "Europe/Madrid", 1, false, settings.Disclosures.Revision, true);
        await Assert.ThrowsAsync<UnauthorizedAccessException>(() => f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.MemberId, valid)));
        foreach (var request in new[] { valid with { ExpiryDays = 0 }, valid with { ExpiryDays = 31 },
            valid with { ReadTimeZone = "" }, valid with { ReadTimeZone = "W. Europe Standard Time" },
            valid with { Capabilities = ["Everything"] }, valid with { AllSharedResources = false },
            valid with { AcknowledgeExternalProcessing = false }, valid with { DisclosureRevision = "stale" } })
            await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, request)));
        var issued = await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, valid with { ExpiryDays = 30 }));
        Assert.Equal("Granted", issued.State);
        await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, valid)));
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        var renewed = await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId, valid));
        Assert.NotEqual(issued.Id, renewed.Id);
        await using var db = f.Open(); var old = await db.Set<TelegramReadGrantRecord>().SingleAsync(x => x.Id == issued.Id);
        Assert.NotNull(old.RevokedAtUtc); Assert.Equal(1, await db.Set<TelegramReadGrantRecord>().CountAsync(x => x.RevokedAtUtc == null));
    }

    [TelegramPostgreSqlFact]
    public async Task DisclosuresExposeNoCredentialOrEndpointAndRouteChangeRejectsAdmissionUntilNewConsent()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); var h = await TelegramAnswerHarness.CreateAsync(f);
        f.Routes.Targets = [f.Routes.Targets[0] with { ApiKey = "SYNTHETIC-CREDENTIAL-MUST-NOT-LEAK" }];
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        var wire = JsonSerializer.Serialize(settings);
        Assert.DoesNotContain("SYNTHETIC-CREDENTIAL", wire); Assert.DoesNotContain("provider.fixture", wire);
        Assert.Contains("Telegram", settings.Disclosures.Explanation); Assert.Contains("24 horas", settings.Disclosures.Explanation);
        f.Routes.Targets = [f.Routes.Targets[0] with { Endpoint = "https://different.fixture.invalid/v1/chat/completions" }];
        settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        Assert.False(settings.Grant!.IsCurrent); Assert.Equal("disclosures_changed", settings.Grant.Reason);
        await h.Process([TelegramIngressPrivacyTests.Update("@fixture_bot agenda de hoy",
            new[] { new { type = "mention", offset = 0, length = 12 } }, sent: f.Clock.Now.UtcDateTime)]);
        await using var db = f.Open(); Assert.Empty(await db.Set<TelegramExecutionRecord>().ToListAsync());
        Assert.Equal(0, f.Assistant.Calls); Assert.Empty(f.Messages.Sent);
    }

    [TelegramPostgreSqlFact]
    public async Task ExpiryIsTerminalAndGrantAuditExpiresNinetyDaysAfterRevocation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(); await TelegramAnswerHarness.CreateAsync(f);
        f.Clock.Now = f.Clock.Now.AddDays(1);
        await using var db = f.Open();
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<ITelegramTransientBodies>(), f.Clock.Now.UtcDateTime, default);
        var grant = await db.Set<TelegramReadGrantRecord>().SingleAsync(); Assert.NotNull(grant.RevokedAtUtc);
        Assert.True(await db.Set<TelegramSecurityAuditRecord>().AnyAsync(x => x.GrantId == grant.Id));
        f.Clock.Now = f.Clock.Now.AddDays(90);
        await TelegramExecutionRetention.PurgeAsync(db, f.Services.GetRequiredService<ITelegramTransientBodies>(), f.Clock.Now.UtcDateTime, default);
        Assert.Empty(await db.Set<TelegramReadGrantRecord>().ToListAsync());
        Assert.False(await db.Set<TelegramSecurityAuditRecord>().AnyAsync(x => x.GrantId == grant.Id));
        Assert.NotEmpty(await db.Set<TelegramStreamRecord>().ToListAsync());
    }
}
