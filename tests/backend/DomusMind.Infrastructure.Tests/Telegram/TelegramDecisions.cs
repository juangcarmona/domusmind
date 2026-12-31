using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Contracts.Chats.Telegram;
using DomusMind.Domain.Family;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

/// <summary>The decision of a manager for a verified group, stored directly so that a test can start from any state of it.</summary>
internal static class TelegramDecisions
{
    internal static async Task<TelegramReadGrantRecord> AllowReadingAsync(this TelegramDatabaseFixture f, bool inference = false,
        IReadOnlyList<string>? capabilities = null, string zone = "Europe/Madrid")
    {
        await f.SetTimeZoneAsync(zone);
        await using var db = f.Open();
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync(item => item.FamilyId == f.FamilyId && item.State == "Verified");
        var grant = new TelegramReadGrantRecord
        {
            Id = Guid.NewGuid(), PairingId = pairing.Id, FamilyId = f.FamilyId, AuthorizerUserId = f.ManagerId, PairingGeneration = pairing.Generation,
            CapabilitiesJson = System.Text.Json.JsonSerializer.Serialize(capabilities ?? TelegramReadScope.HouseholdCapabilities),
            ReadTimeZone = zone, AllowInference = inference, DisclosedRouteRevision = (await f.DisclosureAsync()).Revision,
            CreatedAtUtc = f.Clock.Now.UtcDateTime,
        };
        db.Set<TelegramReadGrantRecord>().Add(grant);
        await db.SaveChangesAsync();
        return grant;
    }

    internal static async Task WithdrawReadingAsync(this TelegramDatabaseFixture f)
    {
        await using var db = f.Open();
        foreach (var grant in await db.Set<TelegramReadGrantRecord>().Where(item => item.FamilyId == f.FamilyId && item.RevokedAtUtc == null).ToListAsync())
        {
            grant.RevokedAtUtc = f.Clock.Now.UtcDateTime;
            grant.Revision++;
        }
        await db.SaveChangesAsync();
    }

    internal static async Task<TelegramReadDisclosures> DisclosureAsync(this TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramReadDisclosurePolicy>().ReadAsync(default);
    }

    internal static async Task SetTimeZoneAsync(this TelegramDatabaseFixture f, string zone)
    {
        await using var db = f.Open();
        var household = await db.Families.SingleAsync(item => item.Id == FamilyId.From(f.FamilyId));
        household.UpdateSettings(household.Name, "es", null, null, f.Clock.Now.UtcDateTime, zone);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();
    }

    /// <summary>Starts, changes or stops the daily summary from the state that the settings screen shows.</summary>
    internal static async Task<TelegramMutationResult> SummaryAsync(this TelegramDatabaseFixture f, bool publish = true, string at = "09:00") =>
        await f.Send(await f.SummaryRequestAsync(publish, at));

    internal static async Task<SaveTelegramSharedAgendaCommand> SummaryRequestAsync(this TelegramDatabaseFixture f, bool publish = true, string at = "09:00")
    {
        var current = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        return new(f.FamilyId, f.ManagerId, new(pairing.Id, pairing.Generation, current.GrantRevision, current.JobRevision,
            (await f.DisclosureAsync()).Revision, publish, at));
    }
}
