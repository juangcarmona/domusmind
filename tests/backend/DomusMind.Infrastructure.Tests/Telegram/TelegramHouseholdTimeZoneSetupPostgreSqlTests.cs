using DomusMind.Application.Abstractions.Persistence;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Modules.Family.Contracts;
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
    public async Task Household_time_zone_setup_preserves_legacy_occurrence_and_requires_fresh_Telegram_activation()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: RegisterZoneSetup);
        f.Clock.Now = DateTimeOffset.Parse("2026-12-21T07:55:00Z");
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var legacyId = await EnableLegacy(f, "Europe/Madrid", "Día del Jersey horrible (sintético)");
        await Tick(f, "2026-12-21T08:00:00Z");
        var occurrence = Assert.IsType<Guid>(await Schedule(f, legacyId));
        Assert.True(await h.Produce(occurrence));
        await h.Deliver(occurrence);
        var legacy = await Job(f, legacyId);
        var pair = await PairingRow(f);

        await Tick(f, "2026-12-21T23:10:00Z");
        var before = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.Null(before.TimeZone);
        Assert.Equal("Europe/Madrid", before.LegacyPublication?.TimeZone);
        Assert.Equal("09:00", before.LegacyPublication?.AtLocal);
        var missingZone = await Request(f, publish: false);
        var missing = await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(missingZone));
        Assert.Equal("household_time_zone_required", missing.Code);

        var confirmed = await f.Send(new ConfirmFamilyTimeZoneCommand(f.FamilyId, f.ManagerId, "Europe/Madrid"));
        Assert.Equal("Europe/Madrid", confirmed.TimeZoneId);

        var read = await Request(f, publish: false);
        var wrongZone = read with { Request = read.Request with { ExpectedTimeZone = "Europe/Paris" } };
        Assert.Equal("household_time_zone_changed",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(wrongZone))).Code);

        read = read with { Request = read.Request with { ExpectedTimeZone = confirmed.TimeZoneId } };
        f.Bot.Count = 3;
        Assert.Equal("audience_unverified",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => f.Send(read))).Code);
        var partial = await f.Query(new GetTelegramSharedAgendaQuery(f.FamilyId, f.ManagerId));
        Assert.Equal("Europe/Madrid", partial.TimeZone);
        Assert.Null(partial.GrantId);

        f.Bot.Count = 2;
        var checkpoint = new AudienceCheckpoint(f);
        var activating = f.Send(read);
        await checkpoint.WaitAsync();
        try { await SetHouseholdZone(f, "Europe/Paris"); }
        finally { checkpoint.Release(); }
        Assert.Equal("configuration_changed",
            (await Assert.ThrowsAsync<TelegramOperationException>(() => activating)).Code);
        await SetHouseholdZone(f);
        await f.Send(read);
        var query = await h.Mention("@fixture_bot ¿Qué hay hoy?");
        Assert.True(await h.Produce(query));
        await h.Deliver(query);
        Assert.Contains("martes 22 de diciembre de 2026 · Europe/Madrid", f.Messages.Sent.Last().Text);
        var kept = await Job(f, legacyId);
        Assert.Equal("Enabled", kept.State);
        Assert.Equal(legacy.Revision, kept.Revision);
        Assert.Equal(legacy.GrantId, kept.GrantId);
        Assert.Equal(legacy.GrantRevision, kept.GrantRevision);
        Assert.Equal(legacy.LastExecutionId, kept.LastExecutionId);
        Assert.Equal(new DateOnly(2026, 12, 21), kept.LocalDateFence);
        Assert.Equal(pair.Revision, (await PairingRow(f)).Revision);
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
