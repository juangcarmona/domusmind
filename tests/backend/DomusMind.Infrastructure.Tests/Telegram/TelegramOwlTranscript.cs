using DomusMind.Modules.Calendar;
using DomusMind.Modules.Calendar.Contracts;
using DomusMind.Modules.Platform.Contracts;
using DomusMind.Application.Features.Chats.Telegram;
using DomusMind.Domain.Calendar.ValueObjects;
using DomusMind.Infrastructure.Integrations.Telegram;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.Extensions.DependencyInjection;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramFamilyActionsPostgreSqlTests;
using static DomusMind.Infrastructure.Tests.Telegram.TelegramShoppingPostgreSqlTests;

namespace DomusMind.Infrastructure.Tests.Telegram;

internal static class TelegramOwlTranscript
{
    internal static async Task<ShoppingScenario> OpenAsync(ITelegramOwlCoordinator coordinator, IInterceptor? fault = null,
        IHouseholdProposalAdmission? householdAgents = null)
    {
        var scenario = await ShoppingScenario.CreateAsync(fault, configure: services =>
        {
            services.AddSingleton<ITelegramFamilyActionPlanner, FixedAbsentPlanner>();
            services.AddSingleton(coordinator);
            if (householdAgents is not null) services.AddSingleton(householdAgents);
            services.AddScoped<TelegramFamilyActionPlanning>();
            services.AddScoped<TelegramOwlReceipts>();
            services.AddScoped<TelegramOwlAgenda>();
        }, enableLegacyApproval: false, readCapabilities: ["Agenda", "Lists"]);
        var f = scenario.Answers.Fixture;
        await EnableAgendaActionsAsync(f, approve: false);
        await TelegramShoppingWorkflowPostgreSqlTests.ApprovePreviousDisclosure(f);
        await f.Send(new ScheduleEvent.Command("Cena familiar", f.FamilyId, scenario.Answers.Day.ToString("yyyy-MM-dd"),
            "19:00", null, null, null, null, [f.ManagerPersonId], null, f.ManagerId));
        return scenario;
    }

    internal static async Task<OwlTranscriptResult> CompleteAsync(ShoppingScenario scenario, bool waitBeforeConfirmation = false,
        LoseCommittedShoppingAcknowledgement? fault = null)
    {
        var h = scenario.Answers;
        var f = h.Fixture;
        await using var db = f.Open();

        await Reply(h, "@fixture_bot Crea una lista de la compra para Navidad", 400);
        Assert.Empty(await db.Lists.ToListAsync());
        if (waitBeforeConfirmation)
        {
            await using var scope = f.Services.CreateAsyncScope();
            f.Clock.Now = f.Clock.Now.AddSeconds(35);
            var streams = scope.ServiceProvider.GetRequiredService<TelegramStreamStore>();
            Assert.Equal(1, await streams.RenewAsync(TelegramDatabaseFixture.BotId, h.Lease.OwnerId, h.Lease.Epoch, default));
            f.Clock.Now = f.Clock.Now.AddSeconds(30);
        }
        await ButtonReply(h, 401, "Crear lista");
        Assert.Equal(2, (await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync()).FamilyActionDisclosureRevision);
        var navidad = Assert.Single(await db.Lists.AsNoTracking().ToListAsync());
        var lost = await ReconcileAsync(f);
        Assert.False(lost);

        var expansion = await Reply(h, "@fixture_bot Añade 2 litros de leche", 402);
        Assert.Contains("Navidad", expansion, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("2 litros", expansion);
        await h.Process([Press(f, 403, "Activar y añadir", sender: TelegramDatabaseFixture.HumanId + 1)]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 403));
        var repeat = Press(f, 405, "Activar y añadir");
        fault?.Arm();
        await ButtonReply(h, 404, "Activar y añadir");
        if (fault is not null) Assert.True(fault.FaultOccurred);
        await h.Process([repeat]);
        Assert.Single(await scenario.Items(navidad.Id.Value));

        await Reply(h, "@fixture_bot Crea una lista de la compra llamada Compra semanal", 406);
        await ButtonReply(h, 407, "Crear lista");
        var weeklyResult = f.Messages.Keyboards.Last().MessageId;
        await Reply(h, "@fixture_bot Añade pan", 408);
        await ButtonReply(h, 409, "Añadir productos");
        var weekly = Assert.Single(await db.Lists.AsNoTracking().ToListAsync(), list => list.Id != navidad.Id);
        Assert.Contains("semanal", weekly.Name.Value, StringComparison.OrdinalIgnoreCase);

        Assert.Contains("Cena familiar", await Reply(h, "@fixture_bot ¿Qué toca hoy?", 410), StringComparison.OrdinalIgnoreCase);
        Assert.True(await (from receipt in db.Set<TelegramOwlReceipt>()
            join source in db.Set<TelegramExecutionRecord>() on receipt.ExecutionId equals source.Id
            where source.UpdateId == 410 && !source.IsShoppingAction && receipt.Outcome == "read"
            select receipt).AnyAsync());
        var agendaOffer = await Reply(h, "@fixture_bot Añade un ensayo para mí mañana a las 20:00", 411);
        Assert.Contains("20:00", agendaOffer);
        var agendaLabel = f.Messages.Keyboards.Last().Buttons[0].Text;
        await ButtonReply(h, 412, agendaLabel);
        var rehearsal = Assert.Single(await db.CalendarEvents.AsNoTracking().ToListAsync(),
            entry => entry.Title.Value.Contains("ensayo", StringComparison.OrdinalIgnoreCase));
        Assert.Equal(h.Day.AddDays(1), rehearsal.Time.Date);
        Assert.Equal(new TimeOnly(20, 0), rehearsal.Time.Time);
        Assert.Equal(EventTimeKind.Moment, rehearsal.Time.Kind);
        Assert.Equal(f.ManagerPersonId, Assert.Single(rehearsal.ParticipantIds).Value);
        Assert.True(await (from receipt in db.Set<TelegramOwlReceipt>()
            join source in db.Set<TelegramExecutionRecord>() on receipt.ExecutionId equals source.Id
            where source.UpdateId == 412 && receipt.Outcome == "applied" && receipt.ResourceId == null
            select receipt).AnyAsync());
        var focusAfterAgenda = await Reply(h, "@fixture_bot ¿Qué queda por comprar?", 413);
        Assert.Contains("pan", focusAfterAgenda, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("leche", focusAfterAgenda, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Volvamos a Navidad", 414), StringComparison.OrdinalIgnoreCase);
        Assert.Single(await scenario.Items(navidad.Id.Value));
        await Reply(h, "@fixture_bot Añade turrón", 415);
        await ButtonReply(h, 416, "Añadir productos");

        await h.Process([ClockReply(f, 417, weeklyResult, TelegramDatabaseFixture.HumanId + 1, "Añade huevos")]);
        Assert.False(await db.Set<TelegramExecutionRecord>().AnyAsync(row => row.UpdateId == 417));
        var eggs = await Accept(h, ClockReply(f, 418, weeklyResult, text: "Añade 6 huevos"), 418);
        Assert.True(await h.Produce(eggs));
        await h.Deliver(eggs);
        Assert.Contains("semanal", f.Messages.Sent.Last().Text, StringComparison.OrdinalIgnoreCase);
        await ButtonReply(h, 419, "Añadir productos");

        Assert.Contains("Navidad", await Reply(h, "@fixture_bot Volvamos a Navidad", 420), StringComparison.OrdinalIgnoreCase);
        await Reply(h, "@fixture_bot Marca la leche como comprada", 421);
        await ButtonReply(h, 422, "Marcar comprados");
        var navPending = await Reply(h, "@fixture_bot ¿Qué queda por comprar en la lista Navidad?", 423);
        Assert.Contains("turrón", navPending, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("leche", navPending, StringComparison.OrdinalIgnoreCase);
        var weekPending = await Reply(h, "@fixture_bot ¿Qué queda por comprar en la lista Compra semanal?", 424);
        Assert.Contains("pan", weekPending, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("huevos", weekPending, StringComparison.OrdinalIgnoreCase);
        Assert.DoesNotContain("turrón", weekPending, StringComparison.OrdinalIgnoreCase);

        var nav = (await scenario.Items(navidad.Id.Value)).ToDictionary(i => i.Name.Value, StringComparer.OrdinalIgnoreCase);
        var week = (await scenario.Items(weekly.Id.Value)).ToDictionary(i => i.Name.Value, StringComparer.OrdinalIgnoreCase);
        Assert.Equal(2, nav.Count);
        Assert.Equal(2, week.Count);
        Assert.Equal("2 litros", nav["leche"].Quantity);
        Assert.True(nav["leche"].Checked);
        Assert.False(nav["turrón"].Checked);
        Assert.Equal("6", week["huevos"].Quantity);
        Assert.All(week.Values, i => Assert.False(i.Checked));
        Assert.Equal(0, await db.Database.SqlQueryRaw<int>("SELECT COUNT(*)::integer AS \"Value\" FROM inbox.inbox_items").SingleAsync());
        var proposals = await db.Set<TelegramShoppingProposal>().AsNoTracking().Where(p => p.ShoppingResult != null).ToListAsync();
        Assert.Equal(7, proposals.Count);
        var items = nav.Values.Concat(week.Values).Select(i => i.Id.Value).ToHashSet();
        Assert.All(proposals.SelectMany(p => p.ShoppingItemIds ?? []), id => Assert.Contains(id, items));
        Assert.Equal(nav["leche"].Id.Value, Assert.Single(Assert.Single(proposals, p => p.ShoppingResult == "purchased").ShoppingItemIds!));
        var pairing = await db.Set<TelegramPairingRecord>().AsNoTracking().SingleAsync();
        Assert.Equal(3, pairing.FamilyActionDisclosureRevision);
        Assert.Null(pairing.ShoppingAuthorizerUserId);
        for (var pass = 0; pass < 4 && await db.Set<TelegramOwlReceipt>().AnyAsync(r => !r.Closed); pass++)
            Assert.True(await ReconcileAsync(f));
        Assert.Equal(0, await db.Set<TelegramOwlReceipt>().CountAsync(r => !r.Closed));
        return new(navidad.Id.Value, weekly.Id.Value, nav["leche"].Id.Value, nav["turrón"].Id.Value,
            week["pan"].Id.Value, week["huevos"].Id.Value);
    }

    private static async Task<bool> ReconcileAsync(TelegramDatabaseFixture f)
    {
        await using var scope = f.Services.CreateAsyncScope();
        return await scope.ServiceProvider.GetRequiredService<TelegramOwlReceipts>().ReconcileAsync(null, default);
    }

    internal sealed record OwlTranscriptResult(Guid NavidadListId, Guid WeeklyListId, Guid MilkItemId, Guid NougatItemId,
        Guid BreadItemId, Guid EggsItemId);

    private sealed class FixedAbsentPlanner : ITelegramFamilyActionPlanner
    {
        public Task<TelegramFamilyIntent> PlanAsync(TelegramFamilyActionInput input, CancellationToken ct) =>
            throw new InvalidOperationException("The Owl transcript must not use the legacy planner.");
    }
}

internal sealed class LoseFirstOwlAcknowledgement(ITelegramOwlCoordinator inner) : ITelegramOwlCoordinator
{
    private bool lose = true;
    public Guid? RetriedReceiptId { get; private set; }

    public Task<TelegramOwlTurn?> TurnAsync(TelegramOwlSubject subject, Guid turnId, string text, DateOnly? date,
        IReadOnlyList<string> allowedIntents, Guid? replyToReceiptId, TelegramOwlChoice? choice, CancellationToken ct) =>
        inner.TurnAsync(subject, turnId, text, date, allowedIntents, replyToReceiptId, choice, ct);

    public async Task<bool> AcknowledgeAsync(TelegramOwlSubject subject, Guid turnId, Guid receiptId, string outcome,
        Guid? resourceId, string? resourceName, CancellationToken ct)
    {
        var acknowledged = await inner.AcknowledgeAsync(subject, turnId, receiptId, outcome, resourceId, resourceName, ct);
        if (acknowledged && lose)
        {
            lose = false;
            RetriedReceiptId = receiptId;
            return false;
        }
        return acknowledged;
    }
}
