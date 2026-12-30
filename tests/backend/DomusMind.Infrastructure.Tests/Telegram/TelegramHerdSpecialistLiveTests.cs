using System.Text.Json;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Application.Abstractions.Integrations.Herd;
using DomusMind.Domain.Calendar;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Domain.Family;
using DomusMind.Domain.Shared;
using DomusMind.Infrastructure.Integrations.Herd;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;

namespace DomusMind.Infrastructure.Tests.Telegram;

public sealed class HerdSpecialistLiveFactAttribute : FactAttribute
{
    public HerdSpecialistLiveFactAttribute()
    {
        if (string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMUSMIND_HERD_PAIRING_EXCHANGE")) ||
            string.IsNullOrEmpty(Environment.GetEnvironmentVariable("DOMUSMIND_TEST_POSTGRES")))
            Skip = "The specialist qualification uses disposable PostgreSQL and an explicitly configured synthetic Herd listener.";
    }
}

public sealed class TelegramHerdSpecialistLiveTests
{
    [HerdSpecialistLiveFact]
    public async Task NamedSpecialistUsesTheActualAuthorizedPairingAndDirectReadsBypassHerd()
    {
        var config = new ConfigurationBuilder().AddEnvironmentVariables().Build();
        await using var clientServices = new ServiceCollection().AddHerdFamilySynthesis(config).BuildServiceProvider();
        var captured = new ObservedHerd(clientServices.GetRequiredService<IHerdFamilySynthesisClient>());
        await using var f = await TelegramDatabaseFixture.CreateAsync(configure: services =>
            services.AddSingleton<IHerdFamilySynthesisClient>(captured));
        f.Clock.Now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var h = await TelegramAnswerHarness.CreateAsync(f, inference: true, capabilities: ["Agenda", "Lists"]);
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        Assert.NotNull(settings.Disclosures.HerdDisclosureRevision);
        var pairing = (await f.Query(new GetTelegramIntegrationQuery(f.FamilyId, f.ManagerId))).Pairing!;
        Assert.Equal("Verified", pairing.State);
        var synthetic = Environment.GetEnvironmentVariable("DOMUSMIND_HERD_PAIRING_EXCHANGE")!;
        var pairingFile = Path.Combine(synthetic, "requested.json");
        var registeredFile = Path.Combine(synthetic, "registered");
        await File.WriteAllTextAsync(pairingFile, JsonSerializer.Serialize(new
        {
            householdId = f.FamilyId, audienceId = pairing.Id, operations = new[] { "agenda", "lists" },
        }));
        using var wait = new CancellationTokenSource(TimeSpan.FromMinutes(8));
        while (!File.Exists(registeredFile)) await Task.Delay(TimeSpan.FromSeconds(1), wait.Token);

        f.Clock.Now = DateTimeOffset.FromUnixTimeSeconds(DateTimeOffset.UtcNow.ToUnixTimeSeconds());
        var day = DateOnly.FromDateTime(TimeZoneInfo.ConvertTime(f.Clock.Now,
            TimeZoneInfo.FindSystemTimeZoneById("Europe/Madrid")).DateTime);
        await using (var seed = f.Open())
        {
            await seed.Set<TelegramStreamRecord>().ExecuteUpdateAsync(setters => setters
                .SetProperty(x => x.LeaseExpiresAtUtc, f.Clock.Now.UtcDateTime.AddSeconds(60))
                .SetProperty(x => x.LastPollAtUtc, f.Clock.Now.UtcDateTime));
            var family = FamilyId.From(f.FamilyId);
            seed.CalendarEvents.AddRange(
                CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("Visita presencial al museo"),
                    null, EventTime.Moment(day, new TimeOnly(11, 0)), HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime),
                CalendarEvent.Create(CalendarEventId.New(), family, EventTitle.Create("Videollamada remota desde casa"),
                    null, EventTime.Moment(day, new TimeOnly(12, 0)), HexColor.From("#AABBCC"), f.Clock.Now.UtcDateTime));
            await seed.SaveChangesAsync();
            await seed.SaveCalendarAsync();
        }

        const string question = "@fixture_bot Shepherd, ¿Qué compromiso de hoy parece requerir desplazamiento?";
        var denied = await h.Mention(question);
        Assert.True(await h.Produce(denied));
        await h.Deliver(denied);
        Assert.Contains("DomusMind · consulta directa", f.Messages.Sent[0].Text);
        Assert.DoesNotContain("Herd · Shepherd", f.Messages.Sent[0].Text);
        Assert.Equal(0, captured.Calls);

        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda", "Lists"], true, [], "Europe/Madrid", 1, false,
                settings.Disclosures.Revision, true, settings.Disclosures.HerdDisclosureRevision)));
        var direct = await h.Mention("@fixture_bot ¿Qué hay hoy?", 101);
        Assert.True(await h.Produce(direct));
        await h.Deliver(direct);
        Assert.Contains("DomusMind · consulta directa", f.Messages.Sent[1].Text);
        Assert.Contains("Videollamada remota desde casa", f.Messages.Sent[1].Text);
        Assert.Equal(0, captured.Calls);

        var selected = await h.Mention(question, 102);
        Assert.True(await h.Produce(selected));
        await h.Deliver(selected);
        var reply = f.Messages.Sent[2];
        Assert.Contains("Herd · Shepherd", reply.Text);
        Assert.Contains("Visita presencial al museo", reply.Text);
        Assert.DoesNotContain("Videollamada remota desde casa", reply.Text);
        Assert.DoesNotContain("SENTINEL", reply.Text);
        Assert.Equal(TelegramDatabaseFixture.ChatId, reply.ChatId);
        Assert.Equal(0, f.Assistant.Calls);
        Assert.Equal(1, captured.Calls);
        var provenance = Assert.IsType<HerdFamilySynthesisResult>(captured.Result);
        await using var db = f.Open();
        var receipt = await db.Set<TelegramExecutionRecord>().SingleAsync(item => item.Id == selected);
        Assert.Equal(Guid.ParseExact(provenance.ExecutionId, "N"), receipt.SpecialistExecutionId);
        Assert.Equal(provenance.Model, receipt.SpecialistModel);
        Assert.Equal("DomusMind", receipt.SpecialistSource);
        Assert.DoesNotContain(provenance.ExecutionId, reply.Text);
        await File.WriteAllTextAsync(Path.Combine(synthetic, "result.json"), JsonSerializer.Serialize(new
        {
            executionId = provenance.ExecutionId, source = receipt.SpecialistSource, model = receipt.SpecialistModel,
        }));
    }

    [TelegramPostgreSqlFact]
    public async Task RevokingTheHerdGrantAfterProductionStopsALegacySpecialistReceipt()
    {
        await using var f = await TelegramDatabaseFixture.CreateAsync(
            configure: services => services.AddSingleton<IHerdFamilySynthesisClient>(new DisabledSpecialist()));
        var h = await TelegramAnswerHarness.CreateAsync(f);
        var settings = await f.Query(new GetTelegramReadSettingsQuery(f.FamilyId, f.ManagerId));
        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        await f.Send(new CreateTelegramReadGrantCommand(f.FamilyId, f.ManagerId,
            new(["Agenda"], true, [], "Europe/Madrid", 1, false,
                settings.Disclosures.Revision, true, settings.Disclosures.HerdDisclosureRevision)));

        var id = await h.Mention("/today@fixture_bot");
        Assert.True(await h.Produce(id));
        // Recreate a result already in the outbox when the old specialist route was retired.
        var specialistId = Guid.NewGuid();
        await using (var seed = f.Open())
        {
            var pending = await seed.Set<TelegramExecutionRecord>().SingleAsync(row => row.Id == id);
            var bodies = f.Services.GetRequiredService<DomusMind.Application.Abstractions.Integrations.Telegram.ITelegramTransientBodies>();
            pending.SpecialistExecutionId = specialistId;
            pending.SpecialistSource = "DomusMind";
            pending.SpecialistModel = "synthetic-model";
            bodies.Forget(id, "result");
            pending.ResultCiphertext = bodies.Protect(id, "result", JsonSerializer.Serialize(
                new TelegramProducedAnswer(["Synthetic specialist answer"], "Herd · Shepherd")), pending.BodyExpiresAtUtc);
            await seed.SaveChangesAsync();
        }

        await f.Send(new RevokeTelegramReadGrantCommand(f.FamilyId, f.ManagerId));
        await h.Deliver(id);
        Assert.Empty(f.Messages.Sent);
        await using var db = f.Open();
        var result = await db.Set<TelegramExecutionRecord>().SingleAsync(row => row.Id == id);
        Assert.Equal("Cancelled", result.State);
        Assert.Equal(specialistId, result.SpecialistExecutionId);
        Assert.Equal("DomusMind", result.SpecialistSource);
        Assert.Null(result.ResultCiphertext);
    }

    private sealed class DisabledSpecialist : IHerdFamilySynthesisClient
    {
        public Task<HerdFamilySynthesisResult?> SynthesizeAsync(HerdFamilySynthesisInput input, CancellationToken ct) =>
            throw new InvalidOperationException("The legacy outbox test must not call Herd.");
    }

    private sealed class ObservedHerd(IHerdFamilySynthesisClient actual) : IHerdFamilySynthesisClient
    {
        public HerdFamilySynthesisResult? Result { get; private set; }
        public int Calls { get; private set; }
        public async Task<HerdFamilySynthesisResult?> SynthesizeAsync(HerdFamilySynthesisInput input, CancellationToken ct)
        {
            Calls++;
            Result = await actual.SynthesizeAsync(input, ct);
            return Result;
        }
    }
}
