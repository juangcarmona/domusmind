using DomusMind.Infrastructure.Integrations.Telegram;
using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;
using DomusMind.Modules.Family.Persistence;
using static DomusMind.Modules.Family.ConfirmFamilyTimeZone;
using DomusMind.Domain.Family;
using DomusMind.Domain.Family.ValueObjects;
using DomusMind.Infrastructure.Events;
using DomusMind.Infrastructure.Persistence;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed partial class TelegramSharedAgendaPostgreSqlTests
{
    [TelegramPostgreSqlFact]
    public async Task Household_time_zone_setup_requires_fresh_Telegram_activation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: RegisterZoneSetup);
        f.Clock.Now = DateTimeOffset.Parse("2026-12-21T07:55:00Z");
        var h = await TelegramAnswerHarness.CreateAsync(f);
        await f.WithdrawReadingAsync();
        await using (var family = f.Services.CreateAsyncScope())
            await family.ServiceProvider.GetRequiredService<FamilyDbContext>().Database.ExecuteSqlAsync($"UPDATE family.families SET time_zone_id = NULL");

        await Tick(f, "2026-12-21T23:10:00Z");
        Assert.Null((await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId))).TimeZone);
        await RefusedAsync(f, await f.SummaryRequestAsync(), "household_time_zone_required");

        var confirmed = await f.Send(new ConfirmFamilyTimeZoneCommand(f.FamilyId, f.ManagerId, "Europe/Madrid"));
        Assert.Equal("Europe/Madrid", confirmed.TimeZoneId);
        await RefusedAsync(f, await f.SummaryRequestAsync(), "consent_review_required");
        await f.AllowReadingAsync();

        var save = await f.SummaryRequestAsync();
        await RefusedAsync(f, save with { Request = save.Request with { ExpectedTimeZone = "Europe/Paris" } }, "household_time_zone_changed");

        save = save with { Request = save.Request with { ExpectedTimeZone = confirmed.TimeZoneId } };
        f.Bot.Count = 3;
        await RefusedAsync(f, save, "audience_unverified");
        var partial = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("Europe/Madrid", partial.TimeZone);
        Assert.Null(partial.JobRevision);

        f.Bot.Count = 2;
        var checkpoint = new AudienceCheckpoint(f);
        var activating = f.Send(save);
        await checkpoint.WaitAsync();
        try { await f.SetTimeZoneAsync("Europe/Paris"); }
        finally { checkpoint.Release(); }
        Assert.Equal("configuration_changed",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => activating)).Code);
        await f.SetTimeZoneAsync("Europe/Madrid");
        var pair = await PairingRow(f);
        await f.Send(save);
        Assert.Equal(pair.Revision + 1, (await PairingRow(f)).Revision);
        var query = await h.Mention("/today@fixture_bot");
        Assert.True(await h.Produce(query));
        await h.Deliver(query);
        Assert.Contains("martes 22 de diciembre de 2026 · Europe/Madrid", Assert.Single(f.Messages.Sent).Text);
    }

    [TelegramPostgreSqlFact]
    public async Task Competing_managers_initialize_only_once_and_cannot_overwrite_other_household_settings()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: RegisterZoneSetup);
        var excluded = await Assert.ThrowsAsync<FamilyException>(() =>
            f.Send(new ConfirmFamilyTimeZoneCommand(f.FamilyId, f.MemberId, "Europe/Madrid")));
        Assert.Equal(FamilyErrorCode.AccessDenied, excluded.Code);

        await MakeSecondManager(f);
        await using var db = f.Open();
        await using var settings = await db.Database.BeginTransactionAsync();
        var id = FamilyId.From(f.FamilyId);
        var tracked = await db.Families.SingleAsync(x => x.Id == id);
        Assert.Null(tracked.TimeZoneId);
        tracked.UpdateSettings(FamilyName.Create("Updated family"), "es", "sunday", "dd/MM/yyyy", f.Clock.Now.UtcDateTime);
        await db.SaveFamiliesAsync();
        await db.SaveChangesAsync();

        async Task<string?> Confirm(Guid user, string zone)
        {
            try { return (await f.Send(new ConfirmFamilyTimeZoneCommand(f.FamilyId, user, zone))).TimeZoneId; }
            catch (FamilyException error) when (error.Code == FamilyErrorCode.TimeZoneAlreadyConfigured) { return null; }
        }

        var madrid = Confirm(f.ManagerId, "Europe/Madrid");
        var paris = Confirm(f.MemberId, "Europe/Paris");
        await settings.CommitAsync();
        var winner = Assert.Single((await Task.WhenAll(madrid, paris)).OfType<string>());
        Assert.Equal(winner, await Confirm(f.ManagerId, winner));
        var stored = await db.Families.AsNoTracking().SingleAsync(x => x.Id == id);
        Assert.Equal(winner, stored.TimeZoneId);
        Assert.Equal("Updated family", stored.Name.Value);
        Assert.Equal("es", stored.PrimaryLanguageCode);
        Assert.Equal("sunday", stored.FirstDayOfWeek);
        Assert.Equal("dd/MM/yyyy", stored.DateFormatPreference);
        Assert.Equal(1, await db.EventLog.CountAsync(x => x.EventType == "FamilySettingsUpdated"));
    }

    private static void RegisterZoneSetup(IServiceCollection services)
    {
        services.AddScoped<IFamilyTimeZoneSetupLock, FamilyTimeZoneSetupLock>();
        services.AddScoped<IEventLogWriter, EventLogWriter>();
    }
}
